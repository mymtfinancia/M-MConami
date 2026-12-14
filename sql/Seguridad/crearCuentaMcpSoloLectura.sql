/*
    Ejecutar el script completo en una sesión nueva de SSMS, contra la instancia
    de desarrollo, con permisos para crear logins y usuarios, conceder permisos
    e impersonar al usuario nuevo. Requiere autenticación mixta.

    SELECT y VIEW DEFINITION se conceden en toda Conami_Desarrollo, incluidos
    los objetos que se creen después. Completar la contraseña únicamente en la
    copia local. En una cadena T-SQL, escribir '' para una comilla simple
    dentro de la contraseña. Mantener el secreto fuera de Git.
*/
USE [Conami_Desarrollo];
GO

IF DB_NAME() <> N'Conami_Desarrollo' OR @@TRANCOUNT <> 0
    THROW 51000, N'Ejecuta el script en Conami_Desarrollo y en una sesión sin transacciones abiertas.', 1;

SET XACT_ABORT ON;
SET NOCOUNT ON;

DECLARE @Login sysname = N'sacpro_mcp_lectura';
DECLARE @Contrasena nvarchar(4000) = NULL; -- Completar en la copia local.

IF @Contrasena IS NULL OR DATALENGTH(@Contrasena) NOT BETWEEN 2 AND 256
    THROW 51001, N'Completa la contraseña de la cuenta nueva (hasta 128 caracteres).', 1;

DECLARE @EjecucionHeredada TABLE (Objeto nvarchar(517) NOT NULL);

BEGIN TRY
    BEGIN TRANSACTION;

    IF SUSER_ID(@Login) IS NOT NULL OR DATABASE_PRINCIPAL_ID(@Login) IS NOT NULL
        THROW 51004, N'El login o usuario ya existe. Usa otro nombre para crear una identidad nueva.', 1;

    -- Revisa concesiones de public que excedan el alcance de lectura.
    -- EXECUTE por objeto se bloquea abajo para este usuario, incluidos los procedimientos de diagramas.
    IF EXISTS
    (
        SELECT 1
        FROM sys.database_permissions AS p
        LEFT JOIN sys.objects AS o ON p.class = 1 AND o.object_id = p.major_id
        WHERE p.grantee_principal_id = DATABASE_PRINCIPAL_ID(N'public')
          AND p.state IN ('G', 'W')
          AND p.permission_name NOT IN (N'SELECT', N'VIEW DEFINITION')
          AND (p.class = 3
            OR (o.is_ms_shipped = 0 AND p.permission_name <> N'EXECUTE')
            OR (p.class = 0 AND p.permission_name NOT IN
                (N'CONNECT', N'VIEW ANY COLUMN ENCRYPTION KEY DEFINITION',
                 N'VIEW ANY COLUMN MASTER KEY DEFINITION')))
    )
        THROW 51005, N'El rol public tiene concesiones adicionales. Revisa sus permisos antes de continuar.', 1;

    INSERT INTO @EjecucionHeredada (Objeto)
    SELECT QUOTENAME(SCHEMA_NAME(o.schema_id)) + N'.' + QUOTENAME(o.name)
    FROM sys.database_permissions AS p
    INNER JOIN sys.objects AS o ON o.object_id = p.major_id
    WHERE p.grantee_principal_id = DATABASE_PRINCIPAL_ID(N'public')
      AND p.class = 1 AND p.state IN ('G', 'W') AND p.permission_name = N'EXECUTE'
      AND o.is_ms_shipped = 0;

    DECLARE @LoginSql nvarchar(258) = QUOTENAME(@Login);
    DECLARE @Sql nvarchar(max) = N'CREATE LOGIN ' + @LoginSql + N' WITH PASSWORD = '
        + QUOTENAME(@Contrasena, '''')
        + N', CHECK_POLICY = ON, DEFAULT_DATABASE = [Conami_Desarrollo];';
    EXEC master.sys.sp_executesql @Sql;

    SET @Sql = N'CREATE USER ' + @LoginSql + N' FOR LOGIN ' + @LoginSql + N';'
        + N' GRANT SELECT, VIEW DEFINITION TO ' + @LoginSql + N';';
    EXEC sys.sp_executesql @Sql;

    SELECT @Sql = STRING_AGG(CONVERT(nvarchar(max),
        N'DENY EXECUTE ON OBJECT::' + Objeto + N' TO ' + @LoginSql + N';'), NCHAR(10))
    FROM @EjecucionHeredada;
    IF @Sql IS NOT NULL
        EXEC sys.sp_executesql @Sql;

    EXECUTE AS USER = @Login;
    BEGIN TRY
        IF COALESCE(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'SELECT'), 0) <> 1
           OR COALESCE(HAS_PERMS_BY_NAME(DB_NAME(), 'DATABASE', 'VIEW DEFINITION'), 0) <> 1
           OR EXISTS
        (
            SELECT 1 FROM @EjecucionHeredada
            WHERE HAS_PERMS_BY_NAME(Objeto, 'OBJECT', 'EXECUTE') = 1
        ) OR EXISTS
        (
            SELECT 1 FROM sys.fn_my_permissions(NULL, 'DATABASE')
            WHERE permission_name IN ('INSERT', 'UPDATE', 'DELETE', 'ALTER', 'CONTROL', 'EXECUTE')
        )
            THROW 51006, N'Los permisos efectivos no coinciden con el acceso esperado.', 1;
    END TRY
    BEGIN CATCH
        REVERT;
        THROW;
    END CATCH;
    REVERT;

    COMMIT TRANSACTION;
    SELECT @Login AS LoginCreado, DB_NAME() AS BaseDeDatos,
        N'SELECT, VIEW DEFINITION' AS PermisosConcedidos,
        (SELECT COUNT(*) FROM @EjecucionHeredada) AS ObjetosConExecuteBloqueado;
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0
        ROLLBACK TRANSACTION;
    THROW;
END CATCH;

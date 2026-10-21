CREATE TABLE RH.NotificacionAniversarioLaboral
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_NotificacionAniversarioLaboral PRIMARY KEY,
    ColaboradorId INT NOT NULL,
    UsuarioId UNIQUEIDENTIFIER NOT NULL,
    AnioAniversario INT NOT NULL,
    VistoEn DATETIME NOT NULL CONSTRAINT DF_NotificacionAniversarioLaboral_VistoEn DEFAULT(GETDATE()),

    CONSTRAINT UQ_NotificacionAniversarioLaboral
        UNIQUE (ColaboradorId, UsuarioId, AnioAniversario)
);
GO

CREATE OR ALTER PROCEDURE RH.sp_MarcarAniversariosLaboralesVistos
(
    @UsuarioId UNIQUEIDENTIFIER,
    @AnioAniversario INT,
    @Colaboradores NVARCHAR(MAX)
)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;

    IF @UsuarioId IS NULL OR @AnioAniversario IS NULL
        THROW 52740, 'El usuario y el año son obligatorios.', 1;

    INSERT INTO RH.NotificacionAniversarioLaboral
        (ColaboradorId, UsuarioId, AnioAniversario, VistoEn)
    SELECT DISTINCT TRY_CONVERT(INT, value), @UsuarioId, @AnioAniversario, GETDATE()
    FROM OPENJSON(@Colaboradores)
    WHERE TRY_CONVERT(INT, value) IS NOT NULL
      AND NOT EXISTS
      (
          SELECT 1
          FROM RH.NotificacionAniversarioLaboral n
          WHERE n.ColaboradorId = TRY_CONVERT(INT, value)
            AND n.UsuarioId = @UsuarioId
            AND n.AnioAniversario = @AnioAniversario
      );
END;
GO

# SACPRO
Repositorio base para el sistema de gestión de cartera de créditos

## SQL Server desde Codex

El servidor `sacpro_sql` permite consultar datos de desarrollo e inspeccionar las definiciones de vistas y procedimientos. Usa una identidad de SQL Server dedicada, con `SELECT` sobre los objetos autorizados y `VIEW DEFINITION` donde sea necesario inspeccionar el código SQL. Las escrituras y los cambios de esquema se aplican manualmente según [AGENTS.md](AGENTS.md).

Codex carga la [configuración compartida del MCP](.codex/config.toml) al abrir SACPRO como proyecto de confianza. Necesitas el SDK de .NET 10 y acceso a NuGet para la primera descarga de Alyio.

1. En Windows, abre **Editar las variables de entorno de tu cuenta** y crea `MCPMSSQL_CONNECTION_STRING` en **Variables de usuario**. Usa tu propia cadena de conexión a la base de desarrollo con una cuenta de solo lectura. Mantén esa cadena fuera de Git.
2. Reinicia Codex Desktop, abre SACPRO y comprueba que `/mcp` muestre `sacpro_sql`. Para verificar la conexión, pide a Codex que use `list_profiles` para confirmar `allow_write=false` en el perfil `default` y que ejecute `SELECT DB_NAME() AS BaseActual`.

Para configurar la variable solo durante una sesión de Codex CLI, inicia Codex desde la raíz del repositorio en PowerShell 7 de esta forma.

```powershell
$env:MCPMSSQL_CONNECTION_STRING = Read-Host -Prompt 'Cadena de conexión SQL de solo lectura' -MaskInput
try {
    codex
} finally {
    Remove-Item Env:MCPMSSQL_CONNECTION_STRING -ErrorAction SilentlyContinue
}
```

[Configuración MCP de Codex](https://developers.openai.com/codex/mcp/) · [Alyio.McpMssql en NuGet](https://www.nuget.org/packages/Alyio.McpMssql/1.8.0)

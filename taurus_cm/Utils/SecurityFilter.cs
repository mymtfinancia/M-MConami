using Microsoft.AspNetCore.Mvc;
using Microsoft.AspNetCore.Mvc.Filters;
using Microsoft.Data.SqlClient;
using System.Collections.Generic;
using System.Security.Claims;
using taurus_data.Models.PerfilEmpresa;

namespace taurus_cm.Utils
{
    /// <summary>
    /// Encapsula la lógica de accesos por usuario y por proceso de sistema.
    /// </summary>
    public class SecurityFilter : ActionFilterAttribute
    {
        private readonly string _actionName;
        private readonly string _controller;
        private readonly string _area;
        private string _connString = string.Empty;

        public SecurityFilter(string actionName = "", string controller = "", string area = null)
        {
            _actionName = actionName;
            _controller = controller;
            _area = area;
        }
        public override void OnActionExecuting(ActionExecutingContext context)
        {
            Guid userId = new Guid(context.HttpContext.User.FindFirst(ClaimTypes.NameIdentifier).Value);
            _connString = context.HttpContext.Request.Headers["ConnString"] + "";
            var controller = context.Controller as Controller;

            if (controller != null)
            {
                string area = (string.IsNullOrEmpty(_area) ? context.RouteData.Values["area"] + "" : _area);
                string controlador = (string.IsNullOrEmpty(_controller) ? context.RouteData.Values["controller"] + "" : _controller);
                string accion = (string.IsNullOrEmpty(_actionName) ? context.RouteData.Values["action"] + "" : _actionName);

                SecurityFilterModel menuModel = ObtenerMenu(userId, area, controlador, accion);
                menuModel.UserLogedId = userId;
                menuModel.UserLoged = context.HttpContext.User.Identity.Name;

                if (controller.ViewData.Keys.Contains("ModeloAcceSistema"))
                    controller.ViewData.Remove("ModeloAcceSistema");

                controller.ViewData.Add("ModeloAcceSistema", menuModel);
            }


            //_connString = context.HttpContext.Request.Headers["ConnString"] + "";

            //if (!this.UserHasAccess(userId, _processName))
            //{
            //    context.Result = new RedirectResult("~/Core/Access/NoAccessView");
            //}

            base.OnActionExecuting(context);
        }

        private SecurityFilterModel ObtenerMenu(Guid userId, string area, string controlador, string accion)
        {
            SecurityFilterModel model = new SecurityFilterModel();

            try
            {
                using (SqlConnection conn = new SqlConnection(_connString))
                {
                    conn.Open();

                    using (SqlCommand command = conn.CreateCommand())
                    {
                        command.CommandText = @"SELECT  IdProcesoSistema, IdGrupo, GrupoSistema, NombreProceso,Area, 
                                    Controlador, Accion, IdEstadoProceso,Descripcion
                                FROM Core.[PermisosUsuario_V]
                                WHERE IdEstadoProceso = 1 AND GuidUserId = @GuidUserId
                                ORDER BY IdProcesoSistema;
                                --
                                SELECT DISTINCT IdGrupo, GrupoSistema, IconoGrupo
                                FROM [Core].[PermisosUsuario_V]
                                WHERE IdEstadoProceso = 1 AND GuidUserId = @GuidUserId
                                ORDER BY IdGrupo;
                                --
                                SELECT col.Id AS IdUsuario,col.Puesto, ps.IdGrupo, ps.GrupoSistema, ps.Id AS IdProcesoSistema,
	                                   ps.NombreProceso, ps.Area, ps.Controlador, ps.Accion,
	                                   CAST(CASE WHEN u.Id IS NOT NULL THEN 1 ELSE 0 END AS BIT) AS TienePermiso,
	                                   CAST(ISNULL(u.DescargaReportes, 0) AS BIT) AS DescargaReportes,
	                                   CAST(ISNULL(u.PuedeEditar, 0) AS BIT) AS PuedeEditar,
	                                   CAST(ISNULL(u.PuedeEliminar, 0) AS BIT) AS PuedeEliminar
                                FROM [Core].[ProcesoSistema_V] ps
                                CROSS JOIN Colaborador.DatosGeneralesColaborador col
                                LEFT JOIN [Core].[PermisosUsuario] u ON u.IdProcesoSistema = ps.Id AND u.IdUsuario = col.Id
                                WHERE col.UserId = @GuidUserId
                                AND ps.Area = @Area
                                AND ps.Controlador = @Controlador
                                AND ps.Accion = @Accion;
                                --
                                SELECT Nombre, Eslogan, Celular, SinRiesgo, SmsHabilitado, SmsNuevaSolicitud, SmsConfirmacionPago, 
                                       CelSmsNuevaSol, TipoCalculoCuoa, ImprimirCopiaRecibo, Geolocalizacion, FrecuenciaDeRastreo,
                                       EstadoDeFacturacion, MensajeSistema, ApiKey
                                FROM Parametros.DatosInstitucion;
                                --
                                SELECT c.Id AS IdCaja, c.IdSucursal, s.Nombre AS Sucursal
                                FROM Caja.Cajas c
                                INNER JOIN Colaborador.DatosGeneralesColaborador dgc ON dgc.Sucursal = c.IdSucursal
                                INNER JOIN Catalogo.Sucursal s ON s.Id = c.IdSucursal
                                WHERE dgc.UserId = @GuidUserId and c.IdTipoCaja = 1
                                AND c.IdEstado = 3;
                                --
                                
                                SELECT c.AplicaDispensa ,s.Id, s.TelefonoSucursal
                                FROM [Colaborador].[DatosGeneralesColaborador] c
                                INNER JOIN Catalogo.Sucursal s on c.Sucursal = s.Id	
                                WHERE UserId = @GuidUserId";

                        command.Parameters.AddWithValue("@GuidUserId", userId);

                        command.Parameters.AddWithValue("@Area", area);
                        command.Parameters.AddWithValue("@Controlador", controlador);
                        command.Parameters.AddWithValue("@Accion", accion);

                        using (SqlDataReader reader = command.ExecuteReader())
                        {
                            while (reader.Read())
                            {
                                //Obtiene todos los permisos al menu que tiene el usuario logeado.
                                model.ListaMenu.Add(new MenuSistema()
                                {
                                    IdMenu = (int)reader["IdProcesoSistema"],
                                    IdGrupo = (int)reader["IdGrupo"],
                                    GrupoSistema = reader["GrupoSistema"] + "",
                                    NombreProceso = reader["NombreProceso"] + "",
                                    Area = reader["Area"] + "",
                                    Controlador = reader["Controlador"] + "",
                                    Accion = reader["Accion"] + "",
                                    IdEstado = (int)reader["IdEstadoProceso"],
                                    Descripcion = reader["Descripcion"] + ""
                                });
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read())
                                {
                                    model.ListaGrupoProcesos.Add(new GrupoProcesos()
                                    {
                                        IdGrupo = (int)reader["IdGrupo"],
                                        NombreGrupo = reader["GrupoSistema"] + "",
                                        IconoGrupo = reader["IconoGrupo"] + ""
                                    });
                                }
                            }
                            if (reader.NextResult())
                            {
                                while (reader.Read())
                                {
                                    model.PermisoPorRecurso.IdUsuario = (int)reader["IdUsuario"];
                                    model.PermisoPorRecurso.Puesto = (int)reader["Puesto"];
                                    model.PermisoPorRecurso.IdGrupo = (int)reader["IdGrupo"];
                                    model.PermisoPorRecurso.IdProcesoSistema = (int)reader["IdProcesoSistema"];

                                    model.PermisoPorRecurso.NombreProceso = reader["NombreProceso"] + "";
                                    model.PermisoPorRecurso.GrupoSistema = reader["GrupoSistema"] + "";
                                    model.PermisoPorRecurso.Area = reader["Area"] + "";
                                    model.PermisoPorRecurso.Controlador = reader["Controlador"] + "";
                                    model.PermisoPorRecurso.Accion = reader["Accion"] + "";

                                    model.PermisoPorRecurso.TieneAcceso = (bool)reader["TienePermiso"];
                                    model.PermisoPorRecurso.DescargaReportes = (bool)reader["DescargaReportes"];
                                    model.PermisoPorRecurso.PuedeEliminar = (bool)reader["PuedeEliminar"];
                                    model.PermisoPorRecurso.PuedeEditar = (bool)reader["PuedeEditar"];
                                }
                            }
                            if (reader.NextResult())
                            {
                                if (reader.Read())
                                {
                                    model.PerfilEmpresa.NombreEmpresa  = reader["Nombre"] + "";
                                    model.PerfilEmpresa.Slogan = reader["Eslogan"] + "";
                                    model.PerfilEmpresa.Celular  = reader["Celular"] + "";
                                    model.PerfilEmpresa.SinRiesgo = (bool)reader["SinRiesgo"];

                                    model.PerfilEmpresa.SmsHabilitado = (bool)reader["SmsHabilitado"];
                                    model.PerfilEmpresa.SmsNuevaSolicitud = (bool)reader["SmsNuevaSolicitud"];
                                    model.PerfilEmpresa.SmsConfirmacionPago = (bool)reader["SmsConfirmacionPago"];
                                    model.PerfilEmpresa.CelSmsNuevaSol = reader["CelSmsNuevaSol"] + "";

                                    model.PerfilEmpresa.TipoCalculoCuoa = reader["TipoCalculoCuoa"] + "";
                                    model.PerfilEmpresa.ImprimirCopiaRecibo = (bool)reader["ImprimirCopiaRecibo"];
                                    model.PerfilEmpresa.Geolocalizacion = (bool)reader["Geolocalizacion"];
                                    model.PerfilEmpresa.FrecuenciaDeRastreo = (int)reader["FrecuenciaDeRastreo"];
                                    model.PerfilEmpresa.EstadoDeFacturacion = reader["EstadoDeFacturacion"] as int? ?? 0;
                                    model.PerfilEmpresa.MensajeSistema = reader["MensajeSistema"] + "";
                                    model.PerfilEmpresa.ApiKey = reader["ApiKey"] + "";
                                }
                            }
                            if (reader.NextResult())
                            {
                                if (reader.Read())
                                {
                                    model.InfoCaja.IdCaja = (int)reader["IdCaja"];
                                    model.InfoCaja.IdSucursal = (int)reader["IdSucursal"];
                                    model.InfoCaja.Sucursal = reader["Sucursal"] + "";
                                }
                            }
                            if (reader.NextResult())
                            {
                                if (reader.Read())
                                {
                                    model.AplicaDispensa = (bool)reader["AplicaDispensa"];
                                    model.TelefonoSucursal = reader["TelefonoSucursal"] + "";
                                }
                            }
                        }
                    }

                    conn.Close();
                }
            }
            catch (Exception)
            {
                throw;
            }

            return model;
        }
    }
}
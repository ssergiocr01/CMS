CREATE PROCEDURE [seg].[usp_Usuario_ObtenerPorCorreo]
 @CorreoNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 SELECT [Id], [NombreUsuario], [NombreUsuarioNormalizado], [Correo],
[CorreoNormalizado], [CorreoConfirmado],
 [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
 [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos],
 [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion],
[ModificadoPor]
 FROM [seg].[Usuario]
 WHERE [CorreoNormalizado] = @CorreoNormalizado;
END
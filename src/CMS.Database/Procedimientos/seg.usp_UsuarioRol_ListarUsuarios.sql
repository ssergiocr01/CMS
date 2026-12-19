CREATE PROCEDURE [seg].[usp_UsuarioRol_ListarUsuarios]
 @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 SELECT u.[Id], u.[NombreUsuario], u.[NombreUsuarioNormalizado], u.[Correo], u.
[CorreoNormalizado], u.[CorreoConfirmado],
 u.[NombreCompleto], u.[PasswordHash], u.[SecurityStamp], u.
[ConcurrencyStamp],
 u.[BloqueoHabilitado], u.[FinBloqueo], u.[IntentosFallidos],
 u.[Activo], u.[FechaCreacion], u.[CreadoPor], u.[FechaModificacion], u.
[ModificadoPor]
 FROM [seg].[Usuario] AS u
 INNER JOIN [seg].[UsuarioRol] AS ur ON ur.[UsuarioId] = u.[Id]
 INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
 WHERE r.[NombreNormalizado] = @RolNombreNormalizado
 ORDER BY u.[NombreUsuario];
END
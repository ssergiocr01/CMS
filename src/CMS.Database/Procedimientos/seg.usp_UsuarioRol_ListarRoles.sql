CREATE PROCEDURE [seg].[usp_UsuarioRol_ListarRoles]
 @UsuarioId INT
AS
BEGIN
 SET NOCOUNT ON;
 SELECT r.[Nombre]
 FROM [seg].[UsuarioRol] AS ur
 INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
 WHERE ur.[UsuarioId] = @UsuarioId
 AND r.[Activo] = 1
 ORDER BY r.[Nombre];
END

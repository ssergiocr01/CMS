CREATE PROCEDURE [seg].[usp_UsuarioRol_Agregar]
 @UsuarioId INT,
 @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 INSERT INTO [seg].[UsuarioRol] ([UsuarioId], [RolId])
 SELECT @UsuarioId, r.[Id]
 FROM [seg].[Rol] AS r
 WHERE r.[NombreNormalizado] = @RolNombreNormalizado
 AND NOT EXISTS (SELECT 1
 FROM [seg].[UsuarioRol] AS ur
WHERE ur.[UsuarioId] = @UsuarioId
 AND ur.[RolId] = r.[Id]);
 SELECT @@ROWCOUNT AS [FilasAfectadas];
END
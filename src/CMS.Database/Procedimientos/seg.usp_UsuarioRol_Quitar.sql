CREATE PROCEDURE [seg].[usp_UsuarioRol_Quitar]
 @UsuarioId INT,
 @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 DELETE ur
 FROM [seg].[UsuarioRol] AS ur
 INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.[RolId]
 WHERE ur.[UsuarioId] = @UsuarioId
 AND r.[NombreNormalizado] = @RolNombreNormalizado;
 SELECT @@ROWCOUNT AS [FilasAfectadas];
END
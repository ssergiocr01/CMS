CREATE PROCEDURE [seg].[usp_UsuarioRol_Existe]
 @UsuarioId INT,
 @RolNombreNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 SELECT CAST(CASE WHEN EXISTS (SELECT 1
 FROM [seg].[UsuarioRol] AS ur
 INNER JOIN [seg].[Rol] AS r ON r.[Id] = ur.
[RolId]
 WHERE ur.[UsuarioId] = @UsuarioId
 AND r.[NombreNormalizado] = @RolNombreNormalizado
AND r.[Activo] = 1)
 THEN 1 ELSE 0 END AS BIT) AS [Existe];
END
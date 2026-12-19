CREATE PROCEDURE [seg].[usp_Rol_ObtenerPorId]
 @Id INT
AS
BEGIN
 SET NOCOUNT ON;
 SELECT [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
 [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion],
[ModificadoPor]
 FROM [seg].[Rol]
 WHERE [Id] = @Id;
END
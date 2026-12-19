CREATE PROCEDURE [seg].[usp_Rol_ObtenerPorNombre]
 @NombreNormalizado NVARCHAR (256)
AS
BEGIN
 SET NOCOUNT ON;
 SELECT [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
 [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion],
[ModificadoPor]
 FROM [seg].[Rol]
 WHERE [NombreNormalizado] = @NombreNormalizado;
END

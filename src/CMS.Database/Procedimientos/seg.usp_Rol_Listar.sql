CREATE PROCEDURE [seg].[usp_Rol_Listar]
 @SoloActivos BIT = 1
AS
BEGIN
 SET NOCOUNT ON;
 SELECT [Id], [Nombre], [NombreNormalizado], [Descripcion], [ConcurrencyStamp],
 [Activo], [FechaCreacion], [CreadoPor], [FechaModificacion],
[ModificadoPor]
 FROM [seg].[Rol]
 WHERE (@SoloActivos = 0 OR [Activo] = 1)
 ORDER BY [Nombre];
END

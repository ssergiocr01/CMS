CREATE PROCEDURE [cms].[usp_Sitio_Listar]
    @SoloActivos BIT = 1
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [Activo],
            [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [cms].[Sitio]
    WHERE   (@SoloActivos = 0 OR [Activo] = 1)
    ORDER BY [Nombre];
END
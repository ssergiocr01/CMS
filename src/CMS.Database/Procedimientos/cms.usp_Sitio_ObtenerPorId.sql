CREATE PROCEDURE [cms].[usp_Sitio_ObtenerPorId]
    @Id INT
AS
BEGIN
    SET NOCOUNT ON;

    SELECT  [Id], [Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [Activo],
            [FechaCreacion], [CreadoPor], [FechaModificacion], [ModificadoPor]
    FROM    [cms].[Sitio]
    WHERE   [Id] = @Id;
END
CREATE PROCEDURE [cms].[usp_Sitio_Insertar]
    @Nombre                NVARCHAR (100),
    @Clave                 VARCHAR (50),
    @Descripcion           NVARCHAR (500) = NULL,
    @RequiereAutenticacion BIT = 0,
    @CreadoPor             NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    INSERT INTO [cms].[Sitio] ([Nombre], [Clave], [Descripcion], [RequiereAutenticacion], [CreadoPor])
    VALUES (@Nombre, @Clave, @Descripcion, @RequiereAutenticacion, @CreadoPor);

    SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END
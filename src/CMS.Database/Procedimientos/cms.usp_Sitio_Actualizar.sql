CREATE PROCEDURE [cms].[usp_Sitio_Actualizar]
    @Id                    INT,
    @Nombre                NVARCHAR (100),
    @Clave                 VARCHAR (50),
    @Descripcion           NVARCHAR (500) = NULL,
    @RequiereAutenticacion BIT,
    @ModificadoPor         NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [cms].[Sitio]
    SET     [Nombre]                = @Nombre,
            [Clave]                 = @Clave,
            [Descripcion]           = @Descripcion,
            [RequiereAutenticacion] = @RequiereAutenticacion,
            [FechaModificacion]     = SYSUTCDATETIME(),
            [ModificadoPor]         = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
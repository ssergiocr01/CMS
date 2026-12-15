CREATE PROCEDURE [cms].[usp_Sitio_CambiarEstado]
    @Id            INT,
    @Activo        BIT,
    @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
    SET NOCOUNT ON;

    UPDATE  [cms].[Sitio]
    SET     [Activo]            = @Activo,
            [FechaModificacion] = SYSUTCDATETIME(),
            [ModificadoPor]     = @ModificadoPor
    WHERE   [Id] = @Id;

    SELECT @@ROWCOUNT AS [FilasAfectadas];
END
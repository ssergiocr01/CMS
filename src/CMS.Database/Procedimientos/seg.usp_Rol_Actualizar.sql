CREATE PROCEDURE [seg].[usp_Rol_Actualizar]
 @Id INT,
 @Nombre NVARCHAR (256),
 @NombreNormalizado NVARCHAR (256),
 @Descripcion NVARCHAR (500) = NULL,
 @ConcurrencyStampActual NVARCHAR (100) = NULL,
 @ConcurrencyStampNuevo NVARCHAR (100),
 @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE [seg].[Rol]
 SET [Nombre] = @Nombre,
 [NombreNormalizado] = @NombreNormalizado,
 [Descripcion] = @Descripcion,
 [ConcurrencyStamp] = @ConcurrencyStampNuevo,
 [FechaModificacion] = SYSUTCDATETIME(),
 [ModificadoPor] = @ModificadoPor
 WHERE [Id] = @Id
 AND ([ConcurrencyStamp] = @ConcurrencyStampActual
 OR ([ConcurrencyStamp] IS NULL AND @ConcurrencyStampActual IS NULL));
 SELECT @@ROWCOUNT AS [FilasAfectadas];
END

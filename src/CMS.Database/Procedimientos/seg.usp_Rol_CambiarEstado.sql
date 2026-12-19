CREATE PROCEDURE [seg].[usp_Rol_CambiarEstado]
 @Id INT,
 @Activo BIT,
 @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE [seg].[Rol]
 SET [Activo] = @Activo,
 [FechaModificacion] = SYSUTCDATETIME(),
 [ModificadoPor] = @ModificadoPor
 WHERE [Id] = @Id;
 SELECT @@ROWCOUNT AS [FilasAfectadas];
END

CREATE PROCEDURE [seg].[usp_Usuario_Actualizar]
 @Id INT,
 @NombreUsuario NVARCHAR (256),
 @NombreUsuarioNormalizado NVARCHAR (256),
 @Correo NVARCHAR (256),
 @CorreoNormalizado NVARCHAR (256),
 @CorreoConfirmado BIT,
 @NombreCompleto NVARCHAR (150),
 @PasswordHash NVARCHAR (MAX) = NULL,
 @SecurityStamp NVARCHAR (100) = NULL,
 @ConcurrencyStampActual NVARCHAR (100) = NULL,
 @ConcurrencyStampNuevo NVARCHAR (100),
 @BloqueoHabilitado BIT,
 @FinBloqueo DATETIMEOFFSET (0) = NULL,
 @IntentosFallidos INT,
 @ModificadoPor NVARCHAR (256) = NULL
AS
BEGIN
 SET NOCOUNT ON;
 UPDATE [seg].[Usuario]
 SET [NombreUsuario] = @NombreUsuario,
 [NombreUsuarioNormalizado] = @NombreUsuarioNormalizado,
 [Correo] = @Correo,
 [CorreoNormalizado] = @CorreoNormalizado,
 [CorreoConfirmado] = @CorreoConfirmado,
 [NombreCompleto] = @NombreCompleto,
 [PasswordHash] = @PasswordHash,
 [SecurityStamp] = @SecurityStamp,
 [ConcurrencyStamp] = @ConcurrencyStampNuevo,
 [BloqueoHabilitado] = @BloqueoHabilitado,
 [FinBloqueo] = @FinBloqueo,
 [IntentosFallidos] = @IntentosFallidos,
 [FechaModificacion] = SYSUTCDATETIME(),
 [ModificadoPor] = @ModificadoPor
 WHERE [Id] = @Id
 AND ([ConcurrencyStamp] = @ConcurrencyStampActual
 OR ([ConcurrencyStamp] IS NULL AND @ConcurrencyStampActual IS NULL));
 SELECT @@ROWCOUNT AS [FilasAfectadas];
END

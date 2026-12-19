CREATE PROCEDURE [seg].[usp_Usuario_Insertar]
 @NombreUsuario NVARCHAR (256),
 @NombreUsuarioNormalizado NVARCHAR (256),
 @Correo NVARCHAR (256),
 @CorreoNormalizado NVARCHAR (256),
 @CorreoConfirmado BIT,
 @NombreCompleto NVARCHAR (150),
 @PasswordHash NVARCHAR (MAX) = NULL,
 @SecurityStamp NVARCHAR (100) = NULL,
 @ConcurrencyStamp NVARCHAR (100) = NULL,
 @BloqueoHabilitado BIT,
 @FinBloqueo DATETIMEOFFSET (0) = NULL,
 @IntentosFallidos INT,
 @CreadoPor NVARCHAR (256) = NULL
AS
BEGIN
 SET NOCOUNT ON;
 INSERT INTO [seg].[Usuario]
 ([NombreUsuario], [NombreUsuarioNormalizado], [Correo], [CorreoNormalizado],
[CorreoConfirmado],
 [NombreCompleto], [PasswordHash], [SecurityStamp], [ConcurrencyStamp],
 [BloqueoHabilitado], [FinBloqueo], [IntentosFallidos], [CreadoPor])
 VALUES
 (@NombreUsuario, @NombreUsuarioNormalizado, @Correo, @CorreoNormalizado,
@CorreoConfirmado,
 @NombreCompleto, @PasswordHash, @SecurityStamp, @ConcurrencyStamp,
 @BloqueoHabilitado, @FinBloqueo, @IntentosFallidos, @CreadoPor);
 SELECT CAST(SCOPE_IDENTITY() AS INT) AS [Id];
END
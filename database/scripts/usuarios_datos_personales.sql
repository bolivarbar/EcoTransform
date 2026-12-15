-- Datos personales y clave temporal en seguridad.Usuarios.
-- Se puede ejecutar varias veces: solo crea lo que falta.
USE EcoTransformDB_Diseno;
GO
SET ANSI_NULLS ON;
SET QUOTED_IDENTIFIER ON;
GO
IF COL_LENGTH('seguridad.Usuarios', 'Apellidos') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Apellidos nvarchar(100) NULL;
IF COL_LENGTH('seguridad.Usuarios', 'TipoIdentificacion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD TipoIdentificacion nvarchar(10) NULL;
IF COL_LENGTH('seguridad.Usuarios', 'NumeroIdentificacion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD NumeroIdentificacion nvarchar(13) NULL;
IF COL_LENGTH('seguridad.Usuarios', 'Direccion') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Direccion nvarchar(200) NULL;
IF COL_LENGTH('seguridad.Usuarios', 'Telefono') IS NULL
    ALTER TABLE seguridad.Usuarios ADD Telefono nvarchar(10) NULL;
IF COL_LENGTH('seguridad.Usuarios', 'DebeCambiarContrasena') IS NULL
    ALTER TABLE seguridad.Usuarios ADD DebeCambiarContrasena bit NOT NULL
        CONSTRAINT DF_Usuarios_DebeCambiarContrasena DEFAULT (0);
GO
IF NOT EXISTS (SELECT 1 FROM sys.indexes
               WHERE name = 'UX_Usuarios_NumeroIdentificacion'
                 AND object_id = OBJECT_ID('seguridad.Usuarios'))
    CREATE UNIQUE INDEX UX_Usuarios_NumeroIdentificacion
        ON seguridad.Usuarios (NumeroIdentificacion)
        WHERE NumeroIdentificacion IS NOT NULL;
GO
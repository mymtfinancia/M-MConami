CREATE TABLE Caja.TransaccionComprobante
(
    Id INT IDENTITY(1,1) NOT NULL CONSTRAINT PK_TransaccionComprobante PRIMARY KEY,
    IdTransaccion INT NOT NULL,
    NombreArchivo VARCHAR(255) NOT NULL,
    RutaArchivo VARCHAR(500) NOT NULL,
    Extension VARCHAR(20) NOT NULL,
    MimeType VARCHAR(100) NOT NULL,
    Tamano BIGINT NOT NULL,
    CreadoEn DATETIME NOT NULL CONSTRAINT DF_TransaccionComprobante_CreadoEn DEFAULT (GETDATE()),
    CreadoPorId UNIQUEIDENTIFIER NULL,
    Activo BIT NOT NULL CONSTRAINT DF_TransaccionComprobante_Activo DEFAULT (1),
    CONSTRAINT FK_TransaccionComprobante_Transaccion
        FOREIGN KEY (IdTransaccion) REFERENCES Caja.TransaccionesCaja(Id)
);
GO

CREATE INDEX IX_TransaccionComprobante_IdTransaccion
    ON Caja.TransaccionComprobante (IdTransaccion, Activo);
GO

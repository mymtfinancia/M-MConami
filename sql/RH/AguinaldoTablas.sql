CREATE TABLE [RH].[Aguinaldos](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[Anio] [int] NOT NULL,
	[FechaGeneracion] [date] NOT NULL,
	[EstadoProcesoId] [int] NOT NULL,
	[TotalBruto] [decimal](18, 2) NOT NULL,
	[TotalDeducciones] [decimal](18, 2) NOT NULL,
	[TotalNeto] [decimal](18, 2) NOT NULL,
	[Observacion] [nvarchar](500) NULL,
	[CreadoPorId] [uniqueidentifier] NULL,
	[CreadoEn] [datetime2](0) NOT NULL,
	[ModificadoPorId] [uniqueidentifier] NULL,
	[ModificadoEn] [datetime2](0) NULL,
 CONSTRAINT [PK_Aguinaldos] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [RH].[Aguinaldos] ADD  CONSTRAINT [DF_Aguinaldos_Estado]  DEFAULT ((1)) FOR [EstadoProcesoId]
GO

ALTER TABLE [RH].[Aguinaldos] ADD  CONSTRAINT [DF_Aguinaldos_TotalBruto]  DEFAULT ((0)) FOR [TotalBruto]
GO

ALTER TABLE [RH].[Aguinaldos] ADD  CONSTRAINT [DF_Aguinaldos_TotalDeducciones]  DEFAULT ((0)) FOR [TotalDeducciones]
GO

ALTER TABLE [RH].[Aguinaldos] ADD  CONSTRAINT [DF_Aguinaldos_TotalNeto]  DEFAULT ((0)) FOR [TotalNeto]
GO

ALTER TABLE [RH].[Aguinaldos] ADD  CONSTRAINT [DF_Aguinaldos_CreadoEn]  DEFAULT (sysdatetime()) FOR [CreadoEn]
GO

ALTER TABLE [RH].[Aguinaldos]  WITH CHECK ADD  CONSTRAINT [FK_Aguinaldos_EstadoProcesoRH] FOREIGN KEY([EstadoProcesoId])
REFERENCES [RH].[EstadoProcesoRH] ([Id])
GO

ALTER TABLE [RH].[Aguinaldos] CHECK CONSTRAINT [FK_Aguinaldos_EstadoProcesoRH]
GO


CREATE TABLE [RH].[AguinaldoDetalle](
	[Id] [int] IDENTITY(1,1) NOT NULL,
	[AguinaldoId] [int] NOT NULL,
	[EmpleadoId] [int] NOT NULL,
	[FechaIngreso] [date] NULL,
	[FechaCorte] [date] NOT NULL,
	[SalarioBase] [decimal](18, 2) NOT NULL,
	[SalarioPromedio] [decimal](18, 2) NOT NULL,
	[DiasLaborados] [int] NOT NULL,
	[MesesLaborados] [decimal](10, 2) NOT NULL,
	[MontoAguinaldo] [decimal](18, 2) NOT NULL,
	[INSS] [decimal](18, 2) NOT NULL,
	[IR] [decimal](18, 2) NOT NULL,
	[NetoPagar] [decimal](18, 2) NOT NULL,
	[Observacion] [nvarchar](500) NULL,
	[CreadoEn] [datetime2](0) NOT NULL,
 CONSTRAINT [PK_AguinaldoDetalle] PRIMARY KEY CLUSTERED 
(
	[Id] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON, OPTIMIZE_FOR_SEQUENTIAL_KEY = OFF) ON [PRIMARY]
) ON [PRIMARY]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_SalarioBase]  DEFAULT ((0)) FOR [SalarioBase]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_SalarioPromedio]  DEFAULT ((0)) FOR [SalarioPromedio]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_DiasLaborados]  DEFAULT ((0)) FOR [DiasLaborados]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_Meses]  DEFAULT ((0)) FOR [MesesLaborados]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_Monto]  DEFAULT ((0)) FOR [MontoAguinaldo]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_INSS]  DEFAULT ((0)) FOR [INSS]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_IR]  DEFAULT ((0)) FOR [IR]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_Neto]  DEFAULT ((0)) FOR [NetoPagar]
GO

ALTER TABLE [RH].[AguinaldoDetalle] ADD  CONSTRAINT [DF_AguinaldoDetalle_CreadoEn]  DEFAULT (sysdatetime()) FOR [CreadoEn]
GO

ALTER TABLE [RH].[AguinaldoDetalle]  WITH CHECK ADD  CONSTRAINT [FK_AguinaldoDetalle_Aguinaldo] FOREIGN KEY([AguinaldoId])
REFERENCES [RH].[Aguinaldos] ([Id])
GO

ALTER TABLE [RH].[AguinaldoDetalle] CHECK CONSTRAINT [FK_AguinaldoDetalle_Aguinaldo]
GO

ALTER TABLE [RH].[AguinaldoDetalle]  WITH CHECK ADD  CONSTRAINT [FK_AguinaldoDetalle_Empleado] FOREIGN KEY([EmpleadoId])
REFERENCES [RH].[Empleados] ([Id])
GO

ALTER TABLE [RH].[AguinaldoDetalle] CHECK CONSTRAINT [FK_AguinaldoDetalle_Empleado]
GO



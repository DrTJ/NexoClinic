SET ANSI_NULLS ON
GO
SET QUOTED_IDENTIFIER ON
GO
CREATE TABLE [dbo].[Visits](
	[VisitId] [int] NOT NULL,
	[PatientId] [int] NOT NULL,
	[MainPractitionerId] [int] NOT NULL,
	[VisitDateTime] [datetime] NOT NULL,
	[Description] [nvarchar](max) NOT NULL,
	[PrescriptionCode] [nvarchar](20) NULL,
	[PrescriptionDetails] [nvarchar](max) NOT NULL,
	[AdditionalNotes] [nvarchar](max) NOT NULL,
	[ServicesReceivedSummary] [nvarchar](max) NOT NULL,
PRIMARY KEY CLUSTERED 
(
	[VisitId] ASC
)WITH (PAD_INDEX = OFF, STATISTICS_NORECOMPUTE = OFF, IGNORE_DUP_KEY = OFF, ALLOW_ROW_LOCKS = ON, ALLOW_PAGE_LOCKS = ON) ON [PRIMARY]
) ON [PRIMARY] TEXTIMAGE_ON [PRIMARY]
GO
ALTER TABLE [dbo].[Visits] ADD  DEFAULT (N'') FOR [Description]
GO
ALTER TABLE [dbo].[Visits] ADD  DEFAULT (N'') FOR [PrescriptionDetails]
GO
ALTER TABLE [dbo].[Visits] ADD  DEFAULT (N'') FOR [AdditionalNotes]
GO
ALTER TABLE [dbo].[Visits] ADD  DEFAULT (N'') FOR [ServicesReceivedSummary]
GO
ALTER TABLE [dbo].[Visits]  WITH CHECK ADD  CONSTRAINT [FK_Visits_Patients] FOREIGN KEY([PatientId])
REFERENCES [dbo].[Patients] ([PatientId])
GO
ALTER TABLE [dbo].[Visits] CHECK CONSTRAINT [FK_Visits_Patients]
GO

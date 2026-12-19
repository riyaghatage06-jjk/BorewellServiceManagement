/*
  BorewellCare - WhatsApp feature removal
  Review and back up BorewellServiceDB before running.
  This script only removes the two WhatsApp feature tables.
  It does not drop or recreate any customer, booking, payment, or service data.
*/
IF OBJECT_ID(N'dbo.WhatsAppLinkVerifications', N'U') IS NOT NULL
    DROP TABLE dbo.WhatsAppLinkVerifications;
GO
IF OBJECT_ID(N'dbo.WhatsAppCustomerLinks', N'U') IS NOT NULL
    DROP TABLE dbo.WhatsAppCustomerLinks;
GO

-- Author: Sailen Mondal & Anushka
-- Date: 2026-12-02
-- Purpose: Partition scheme mapping all [PF_AuditLog_Yearly] partitions to [PRIMARY] for LocalDB and cloud compatibility.

CREATE PARTITION SCHEME [PS_AuditLog_Yearly]
AS PARTITION [PF_AuditLog_Yearly]
ALL TO ([PRIMARY]);
GO

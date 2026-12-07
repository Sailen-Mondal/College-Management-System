# CMS.Database/Security

## Overview
Groups database security principals and modular domain schemas for `CMS.Database`, establishing least-privilege role boundaries (`cms_app`, `cms_log_writer`) and 14 isolated domain schemas.

## Subdirectories & Boundaries
- `Roles`: [./Roles/EGM.md](./Roles/EGM.md) - Defines `cms_app` (stored procedure execution only) and `cms_log_writer` (isolated logging writer).
- `Schemas`: [./Schemas/EGM.md](./Schemas/EGM.md) - Defines the 14 modular domain schemas (`adm`, `att`, `audit`, `auth`, `comm`, `exam`, `fac`, `fee`, `ht`, `lib`, `logging`, `mst`, `sis`, `tt`).

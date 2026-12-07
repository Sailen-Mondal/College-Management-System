# CMS.Database/Scripts

## Overview
Groups SSDT deployment scripts executed after schema deployment to configure least-privilege role permissions and seed reference and demo datasets.

## Subdirectories & Boundaries
- `PostDeployment`: [./PostDeployment/EGM.md](./PostDeployment/EGM.md) - Master `Script.PostDeployment.sql` configuring `cms_app`/`cms_log_writer` permissions and invoking all 14 module seed scripts.

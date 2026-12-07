# CMS.Database/auth

## Overview
Groups the database tables and stored procedures for the Authentication and RBAC (`auth`) schema, managing user accounts, roles, permissions, navigation menus, refresh-token sessions with rotation and reuse detection, 2FA OTP challenges, password resets, and login history.

## Subdirectories & Boundaries
- `StoredProcedures`: [./StoredProcedures/EGM.md](./StoredProcedures/EGM.md) - 22 stored procedures for health checks, user CRUD/lockout, RBAC menus/roles/permissions, session rotation/revocation, 2FA verification, and password resets.
- `Tables`: [./Tables/EGM.md](./Tables/EGM.md) - 10 tables (`Users`, `Roles`, `Permissions`, `UserRoles`, `RolePermissions`, `MenuItems`, `UserSessions`, `TwoFactorChallenges`, `PasswordResetTokens`, `LoginHistory`).

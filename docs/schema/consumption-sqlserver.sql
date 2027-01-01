IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetRoles] (
        [Id] nvarchar(450) NOT NULL,
        [Name] nvarchar(256) NULL,
        [NormalizedName] nvarchar(256) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoles] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetUsers] (
        [Id] nvarchar(450) NOT NULL,
        [DisplayName] nvarchar(120) NOT NULL,
        [IsActive] bit NOT NULL,
        [UserName] nvarchar(256) NULL,
        [NormalizedUserName] nvarchar(256) NULL,
        [Email] nvarchar(256) NULL,
        [NormalizedEmail] nvarchar(256) NULL,
        [EmailConfirmed] bit NOT NULL,
        [PasswordHash] nvarchar(max) NULL,
        [SecurityStamp] nvarchar(max) NULL,
        [ConcurrencyStamp] nvarchar(max) NULL,
        [PhoneNumber] nvarchar(max) NULL,
        [PhoneNumberConfirmed] bit NOT NULL,
        [TwoFactorEnabled] bit NOT NULL,
        [LockoutEnd] datetimeoffset NULL,
        [LockoutEnabled] bit NOT NULL,
        [AccessFailedCount] int NOT NULL,
        CONSTRAINT [PK_AspNetUsers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AuditEvents] (
        [Id] bigint NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [BranchId] uniqueidentifier NULL,
        [Action] nvarchar(80) NOT NULL,
        [OccurredAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AuditEvents] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [Branches] (
        [Id] uniqueidentifier NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Address] nvarchar(300) NOT NULL,
        [TimeZoneId] nvarchar(80) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_Branches] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetRoleClaims] (
        [Id] int NOT NULL IDENTITY,
        [RoleId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetRoleClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetRoleClaims_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetUserClaims] (
        [Id] int NOT NULL IDENTITY,
        [UserId] nvarchar(450) NOT NULL,
        [ClaimType] nvarchar(max) NULL,
        [ClaimValue] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserClaims] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AspNetUserClaims_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetUserLogins] (
        [LoginProvider] nvarchar(450) NOT NULL,
        [ProviderKey] nvarchar(450) NOT NULL,
        [ProviderDisplayName] nvarchar(max) NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserLogins] PRIMARY KEY ([LoginProvider], [ProviderKey]),
        CONSTRAINT [FK_AspNetUserLogins_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetUserRoles] (
        [UserId] nvarchar(450) NOT NULL,
        [RoleId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_AspNetUserRoles] PRIMARY KEY ([UserId], [RoleId]),
        CONSTRAINT [FK_AspNetUserRoles_AspNetRoles_RoleId] FOREIGN KEY ([RoleId]) REFERENCES [AspNetRoles] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AspNetUserRoles_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [AspNetUserTokens] (
        [UserId] nvarchar(450) NOT NULL,
        [LoginProvider] nvarchar(450) NOT NULL,
        [Name] nvarchar(450) NOT NULL,
        [Value] nvarchar(max) NULL,
        CONSTRAINT [PK_AspNetUserTokens] PRIMARY KEY ([UserId], [LoginProvider], [Name]),
        CONSTRAINT [FK_AspNetUserTokens_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [UserBranches] (
        [UserId] nvarchar(450) NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_UserBranches] PRIMARY KEY ([UserId], [BranchId]),
        CONSTRAINT [FK_UserBranches_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_UserBranches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE TABLE [WorkspaceSessions] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [SelectedBranchId] uniqueidentifier NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_WorkspaceSessions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_WorkspaceSessions_AspNetUsers_UserId] FOREIGN KEY ([UserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_WorkspaceSessions_Branches_SelectedBranchId] FOREIGN KEY ([SelectedBranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_AspNetRoleClaims_RoleId] ON [AspNetRoleClaims] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [RoleNameIndex] ON [AspNetRoles] ([NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_AspNetUserClaims_UserId] ON [AspNetUserClaims] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_AspNetUserLogins_UserId] ON [AspNetUserLogins] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_AspNetUserRoles_RoleId] ON [AspNetUserRoles] ([RoleId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [EmailIndex] ON [AspNetUsers] ([NormalizedEmail]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [UserNameIndex] ON [AspNetUsers] ([NormalizedUserName]) WHERE [NormalizedUserName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_AuditEvents_BranchId_OccurredAtUtc] ON [AuditEvents] ([BranchId], [OccurredAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Branches_Code] ON [Branches] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_UserBranches_BranchId] ON [UserBranches] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_WorkspaceSessions_SelectedBranchId] ON [WorkspaceSessions] ([SelectedBranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    CREATE INDEX [IX_WorkspaceSessions_UserId_ExpiresAtUtc] ON [WorkspaceSessions] ([UserId], [ExpiresAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228063053_InitialIdentityAndWorkspace'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228063053_InitialIdentityAndWorkspace', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    ALTER TABLE [Branches] ADD [ScheduleRevision] bigint NOT NULL DEFAULT CAST(0 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [Clients] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [NormalizedPhone] nvarchar(20) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Address] nvarchar(500) NOT NULL,
        [Gender] nvarchar(20) NOT NULL,
        [Source] nvarchar(60) NOT NULL,
        [DateOfBirth] date NULL,
        [Anniversary] date NULL,
        [Notes] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_Clients] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Clients_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Clients_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [Employees] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [Kind] nvarchar(20) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Department] nvarchar(80) NOT NULL,
        [Speciality] nvarchar(120) NOT NULL,
        [StartMinute] int NOT NULL,
        [EndMinute] int NOT NULL,
        [WorkingDays] nvarchar(20) NOT NULL,
        [JoinedOn] date NULL,
        CONSTRAINT [PK_Employees] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Employees_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Employees_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [ServiceCategories] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        [NormalizedName] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_ServiceCategories] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ServiceCategories_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ServiceCategories_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [Appointments] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Source] nvarchar(60) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [StartsAtUtc] datetime2 NOT NULL,
        [EndsAtUtc] datetime2 NOT NULL,
        [Total] decimal(19,4) NOT NULL,
        CONSTRAINT [PK_Appointments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Appointments_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Appointments_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Appointments_Clients_BranchId_ClientId] FOREIGN KEY ([BranchId], [ClientId]) REFERENCES [Clients] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [Enquiries] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [Email] nvarchar(256) NOT NULL,
        [Subject] nvarchar(300) NOT NULL,
        [Temperature] nvarchar(10) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [Source] nvarchar(60) NOT NULL,
        [Response] nvarchar(2000) NOT NULL,
        [FollowUpOn] date NOT NULL,
        [AssignedEmployeeId] uniqueidentifier NULL,
        [ClientId] uniqueidentifier NULL,
        CONSTRAINT [PK_Enquiries] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Enquiries_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Enquiries_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Enquiries_Clients_BranchId_ClientId] FOREIGN KEY ([BranchId], [ClientId]) REFERENCES [Clients] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Enquiries_Employees_BranchId_AssignedEmployeeId] FOREIGN KEY ([BranchId], [AssignedEmployeeId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [Services] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [Code] nvarchar(30) NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [DurationMinutes] int NOT NULL,
        [Price] decimal(19,4) NOT NULL,
        [MembershipPrice] decimal(19,4) NOT NULL,
        [RewardPoints] int NOT NULL,
        [Audience] nvarchar(20) NOT NULL,
        [HideOnWebsite] bit NOT NULL,
        CONSTRAINT [PK_Services] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Services_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Services_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Services_ServiceCategories_BranchId_CategoryId] FOREIGN KEY ([BranchId], [CategoryId]) REFERENCES [ServiceCategories] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE TABLE [AppointmentItems] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [ProviderId] uniqueidentifier NOT NULL,
        [ServiceName] nvarchar(120) NOT NULL,
        [ProviderName] nvarchar(120) NOT NULL,
        [DurationMinutes] int NOT NULL,
        [Price] decimal(19,4) NOT NULL,
        [StartsAtUtc] datetime2 NOT NULL,
        [EndsAtUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_AppointmentItems] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AppointmentItems_Appointments_BranchId_AppointmentId] FOREIGN KEY ([BranchId], [AppointmentId]) REFERENCES [Appointments] ([BranchId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_AppointmentItems_Employees_BranchId_ProviderId] FOREIGN KEY ([BranchId], [ProviderId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_AppointmentItems_Services_BranchId_ServiceId] FOREIGN KEY ([BranchId], [ServiceId]) REFERENCES [Services] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_AppointmentItems_BranchId_AppointmentId] ON [AppointmentItems] ([BranchId], [AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_AppointmentItems_BranchId_ProviderId_StartsAtUtc_EndsAtUtc] ON [AppointmentItems] ([BranchId], [ProviderId], [StartsAtUtc], [EndsAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_AppointmentItems_BranchId_ServiceId] ON [AppointmentItems] ([BranchId], [ServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Appointments_BranchId_ClientId] ON [Appointments] ([BranchId], [ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Appointments_BranchId_IsActive] ON [Appointments] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Appointments_BranchId_RequestId] ON [Appointments] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Appointments_BranchId_StartsAtUtc_Status] ON [Appointments] ([BranchId], [StartsAtUtc], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Clients_BranchId_IsActive] ON [Clients] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Clients_BranchId_Name] ON [Clients] ([BranchId], [Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_BranchId_NormalizedPhone] ON [Clients] ([BranchId], [NormalizedPhone]) WHERE [NormalizedPhone] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Employees_BranchId_Code] ON [Employees] ([BranchId], [Code]) WHERE [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Employees_BranchId_IsActive] ON [Employees] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Enquiries_BranchId_AssignedEmployeeId] ON [Enquiries] ([BranchId], [AssignedEmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Enquiries_BranchId_ClientId] ON [Enquiries] ([BranchId], [ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Enquiries_BranchId_FollowUpOn_Status] ON [Enquiries] ([BranchId], [FollowUpOn], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Enquiries_BranchId_IsActive] ON [Enquiries] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_ServiceCategories_BranchId_IsActive] ON [ServiceCategories] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ServiceCategories_BranchId_NormalizedName] ON [ServiceCategories] ([BranchId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Services_BranchId_CategoryId] ON [Services] ([BranchId], [CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Services_BranchId_Code] ON [Services] ([BranchId], [Code]) WHERE [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    CREATE INDEX [IX_Services_BranchId_IsActive] ON [Services] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228070636_Phase2Operations'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228070636_Phase2Operations', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261228073619_ExplicitOperationKeys'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261228073619_ExplicitOperationKeys', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    ALTER TABLE [Branches] ADD [InvoiceSequence] bigint NOT NULL DEFAULT CAST(0 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    ALTER TABLE [Branches] ADD [ReceiptSequence] bigint NOT NULL DEFAULT CAST(0 AS bigint);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE TABLE [Invoices] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [CreatePayload] nvarchar(max) NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [AppointmentId] uniqueidentifier NULL,
        [AppointmentVersion] uniqueidentifier NULL,
        [Number] nvarchar(80) NOT NULL,
        [Status] nvarchar(20) NOT NULL,
        [ClientName] nvarchar(120) NOT NULL,
        [ClientPhone] nvarchar(30) NOT NULL,
        [ClientAddress] nvarchar(500) NOT NULL,
        [BranchName] nvarchar(120) NOT NULL,
        [BranchAddress] nvarchar(300) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TimeZoneId] nvarchar(80) NOT NULL,
        [DiscountKind] nvarchar(10) NOT NULL,
        [DiscountValue] decimal(19,2) NOT NULL,
        [TaxPercent] decimal(5,2) NOT NULL,
        [SubtotalMinor] bigint NOT NULL,
        [DiscountMinor] bigint NOT NULL,
        [TaxMinor] bigint NOT NULL,
        [TotalMinor] bigint NOT NULL,
        [DueOn] date NULL,
        [IssuedAtUtc] datetime2 NULL,
        [VoidedAtUtc] datetime2 NULL,
        [VoidReason] nvarchar(500) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_Invoices] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Invoices_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Invoices_Appointments_BranchId_AppointmentId] FOREIGN KEY ([BranchId], [AppointmentId]) REFERENCES [Appointments] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Invoices_Clients_BranchId_ClientId] FOREIGN KEY ([BranchId], [ClientId]) REFERENCES [Clients] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE TABLE [PaymentReceipts] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [CreatePayload] nvarchar(2000) NOT NULL,
        [Number] nvarchar(80) NOT NULL,
        [ClientId] uniqueidentifier NOT NULL,
        [ClientName] nvarchar(120) NOT NULL,
        [ClientPhone] nvarchar(30) NOT NULL,
        [BranchName] nvarchar(120) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [TimeZoneId] nvarchar(80) NOT NULL,
        [AmountMinor] bigint NOT NULL,
        [Method] nvarchar(20) NOT NULL,
        [Reference] nvarchar(120) NOT NULL,
        [Notes] nvarchar(1000) NOT NULL,
        [ReversedAtUtc] datetime2 NULL,
        [ReversalReason] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_PaymentReceipts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PaymentReceipts_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_PaymentReceipts_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentReceipts_Clients_BranchId_ClientId] FOREIGN KEY ([BranchId], [ClientId]) REFERENCES [Clients] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE TABLE [InvoiceLines] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [Position] int NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [Description] nvarchar(120) NOT NULL,
        [ProviderName] nvarchar(120) NOT NULL,
        [Quantity] int NOT NULL,
        [UnitPriceMinor] bigint NOT NULL,
        [TotalMinor] bigint NOT NULL,
        CONSTRAINT [PK_InvoiceLines] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InvoiceLines_Invoices_BranchId_InvoiceId] FOREIGN KEY ([BranchId], [InvoiceId]) REFERENCES [Invoices] ([BranchId], [Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_InvoiceLines_Services_BranchId_ServiceId] FOREIGN KEY ([BranchId], [ServiceId]) REFERENCES [Services] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE TABLE [PaymentAllocations] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [CreatePayload] nvarchar(2000) NOT NULL,
        [PaymentReceiptId] uniqueidentifier NOT NULL,
        [InvoiceId] uniqueidentifier NOT NULL,
        [AmountMinor] bigint NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [ReversedAtUtc] datetime2 NULL,
        [ReversalReason] nvarchar(600) NOT NULL,
        CONSTRAINT [PK_PaymentAllocations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PaymentAllocations_Invoices_BranchId_InvoiceId] FOREIGN KEY ([BranchId], [InvoiceId]) REFERENCES [Invoices] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PaymentAllocations_PaymentReceipts_BranchId_PaymentReceiptId] FOREIGN KEY ([BranchId], [PaymentReceiptId]) REFERENCES [PaymentReceipts] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_BranchId_InvoiceId] ON [InvoiceLines] ([BranchId], [InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_BranchId_ServiceId] ON [InvoiceLines] ([BranchId], [ServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_Invoices_BranchId_AppointmentId] ON [Invoices] ([BranchId], [AppointmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_Invoices_BranchId_ClientId_Status] ON [Invoices] ([BranchId], [ClientId], [Status]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_Invoices_BranchId_IsActive] ON [Invoices] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Invoices_BranchId_Number] ON [Invoices] ([BranchId], [Number]) WHERE [Number] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Invoices_BranchId_RequestId] ON [Invoices] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_PaymentAllocations_BranchId_InvoiceId] ON [PaymentAllocations] ([BranchId], [InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_PaymentAllocations_BranchId_PaymentReceiptId] ON [PaymentAllocations] ([BranchId], [PaymentReceiptId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PaymentAllocations_BranchId_RequestId] ON [PaymentAllocations] ([BranchId], [RequestId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_PaymentReceipts_BranchId_ClientId] ON [PaymentReceipts] ([BranchId], [ClientId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    CREATE INDEX [IX_PaymentReceipts_BranchId_IsActive] ON [PaymentReceipts] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentReceipts_BranchId_Number] ON [PaymentReceipts] ([BranchId], [Number]) WHERE [Number] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PaymentReceipts_BranchId_RequestId] ON [PaymentReceipts] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230041452_Phase3Billing'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230041452_Phase3Billing', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230043312_BillingPayloadStorage'
)
BEGIN
    DECLARE @var nvarchar(max);
    SELECT @var = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[PaymentReceipts]') AND [c].[name] = N'CreatePayload';
    IF @var IS NOT NULL EXEC(N'ALTER TABLE [PaymentReceipts] DROP CONSTRAINT ' + @var + ';');
    ALTER TABLE [PaymentReceipts] ALTER COLUMN [CreatePayload] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230043312_BillingPayloadStorage'
)
BEGIN
    DECLARE @var1 nvarchar(max);
    SELECT @var1 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[PaymentAllocations]') AND [c].[name] = N'CreatePayload';
    IF @var1 IS NOT NULL EXEC(N'ALTER TABLE [PaymentAllocations] DROP CONSTRAINT ' + @var1 + ';');
    ALTER TABLE [PaymentAllocations] ALTER COLUMN [CreatePayload] nvarchar(max) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230043312_BillingPayloadStorage'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230043312_BillingPayloadStorage', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE TABLE [ExpenseImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [FileFingerprint] nvarchar(64) NOT NULL,
        [SourceSystem] nvarchar(80) NOT NULL,
        [PreviewedByUserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [WarningsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [CommitRequestId] uniqueidentifier NULL,
        [SelectedRowsJson] nvarchar(max) NOT NULL,
        [ImportedCount] int NOT NULL,
        CONSTRAINT [PK_ExpenseImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ExpenseImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ExpenseImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE TABLE [Expenses] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [CreatePayload] nvarchar(max) NOT NULL,
        [SpentOn] date NOT NULL,
        [Type] nvarchar(120) NOT NULL,
        [AmountMinor] bigint NOT NULL,
        [PaymentMode] nvarchar(40) NOT NULL,
        [Recipient] nvarchar(120) NOT NULL,
        [PaidBy] nvarchar(120) NOT NULL,
        [Description] nvarchar(2000) NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [SourceSystem] nvarchar(80) NOT NULL,
        [SourceRecordId] nvarchar(200) NOT NULL,
        [SourceFileName] nvarchar(150) NOT NULL,
        [SourceMetadataJson] nvarchar(max) NOT NULL,
        [SourceRow] int NULL,
        [SourceCreatedAtUtc] datetime2 NULL,
        [MatchFingerprint] nvarchar(64) NOT NULL,
        [ContentFingerprint] nvarchar(64) NOT NULL,
        [ImportBatchId] uniqueidentifier NULL,
        CONSTRAINT [PK_Expenses] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Expenses_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Expenses_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Expenses_ExpenseImportBatches_BranchId_ImportBatchId] FOREIGN KEY ([BranchId], [ImportBatchId]) REFERENCES [ExpenseImportBatches] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ExpenseImportBatches_BranchId_CommitRequestId] ON [ExpenseImportBatches] ([BranchId], [CommitRequestId]) WHERE [CommitRequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE INDEX [IX_ExpenseImportBatches_BranchId_IsActive] ON [ExpenseImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE INDEX [IX_Expenses_BranchId_ImportBatchId] ON [Expenses] ([BranchId], [ImportBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE INDEX [IX_Expenses_BranchId_IsActive] ON [Expenses] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE INDEX [IX_Expenses_BranchId_MatchFingerprint] ON [Expenses] ([BranchId], [MatchFingerprint]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Expenses_BranchId_RequestId] ON [Expenses] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Expenses_BranchId_SourceSystem_SourceRecordId] ON [Expenses] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceSystem] IS NOT NULL AND [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    CREATE INDEX [IX_Expenses_BranchId_SpentOn] ON [Expenses] ([BranchId], [SpentOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230052313_ExpensesAndImport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230052313_ExpensesAndImport', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [Services] ADD [ImportBatchId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [Services] ADD [SourceMetadataJson] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [Services] ADD [SourceRecordId] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [Services] ADD [SourceSystem] nvarchar(80) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [ServiceCategories] ADD [ImportBatchId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [ServiceCategories] ADD [SourceMetadataJson] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    CREATE TABLE [ServiceImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [CommitRequestId] uniqueidentifier NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [ImportedCount] int NOT NULL,
        [CategoriesCreated] int NOT NULL,
        CONSTRAINT [PK_ServiceImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ServiceImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ServiceImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    CREATE INDEX [IX_Services_BranchId_ImportBatchId] ON [Services] ([BranchId], [ImportBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Services_BranchId_SourceSystem_SourceRecordId] ON [Services] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    CREATE INDEX [IX_ServiceCategories_BranchId_ImportBatchId] ON [ServiceCategories] ([BranchId], [ImportBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ServiceImportBatches_BranchId_CommitRequestId] ON [ServiceImportBatches] ([BranchId], [CommitRequestId]) WHERE [CommitRequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    CREATE INDEX [IX_ServiceImportBatches_BranchId_IsActive] ON [ServiceImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [ServiceCategories] ADD CONSTRAINT [FK_ServiceCategories_ServiceImportBatches_BranchId_ImportBatchId] FOREIGN KEY ([BranchId], [ImportBatchId]) REFERENCES [ServiceImportBatches] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    ALTER TABLE [Services] ADD CONSTRAINT [FK_Services_ServiceImportBatches_BranchId_ImportBatchId] FOREIGN KEY ([BranchId], [ImportBatchId]) REFERENCES [ServiceImportBatches] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230140318_ServiceManagementImport'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230140318_ServiceManagementImport', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    CREATE TABLE [ServicePackages] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [NormalizedName] nvarchar(120) NOT NULL,
        [DurationDays] int NOT NULL,
        [ValidUntil] date NOT NULL,
        [Price] decimal(19,4) NOT NULL,
        CONSTRAINT [PK_ServicePackages] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ServicePackages_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ServicePackages_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    CREATE TABLE [PackageItems] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [PackageId] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [Position] int NOT NULL,
        [ServiceName] nvarchar(120) NOT NULL,
        [CategoryName] nvarchar(100) NOT NULL,
        [CategoryId] uniqueidentifier NOT NULL,
        [Quantity] int NOT NULL,
        [UnitPrice] decimal(19,4) NOT NULL,
        CONSTRAINT [PK_PackageItems] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_PackageItems_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_PackageItems_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PackageItems_ServicePackages_BranchId_PackageId] FOREIGN KEY ([BranchId], [PackageId]) REFERENCES [ServicePackages] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_PackageItems_Services_BranchId_ServiceId] FOREIGN KEY ([BranchId], [ServiceId]) REFERENCES [Services] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    CREATE INDEX [IX_PackageItems_BranchId_IsActive] ON [PackageItems] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_PackageItems_BranchId_PackageId_Position] ON [PackageItems] ([BranchId], [PackageId], [Position]) WHERE [PackageId] IS NOT NULL AND [Position] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    CREATE INDEX [IX_PackageItems_BranchId_ServiceId] ON [PackageItems] ([BranchId], [ServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    CREATE INDEX [IX_ServicePackages_BranchId_IsActive] ON [ServicePackages] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ServicePackages_BranchId_NormalizedName] ON [ServicePackages] ([BranchId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261230143241_PackageCatalogue'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261230143241_PackageCatalogue', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [AccountUserId] nvarchar(450) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [Address] nvarchar(500) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [AttendanceId] nvarchar(40) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [DateOfBirth] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [EmergencyPerson] nvarchar(120) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [EmergencyPhone] nvarchar(30) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [Gender] nvarchar(20) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [MonthlySalary] decimal(19,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [ProductCommission] decimal(19,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [ProviderType] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD [ServiceCommission] decimal(19,4) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [Email] nvarchar(256) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [EndMinute] int NOT NULL DEFAULT 1200;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [GstNumber] nvarchar(30) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [Logo] varbinary(max) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [LogoContentType] nvarchar(80) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [Phone] nvarchar(30) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [ProfileVersion] uniqueidentifier NOT NULL DEFAULT '00000000-0000-0000-0000-000000000000';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [SalonName] nvarchar(120) NOT NULL DEFAULT N'Salon Workspace';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [StartMinute] int NOT NULL DEFAULT 480;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Branches] ADD [Website] nvarchar(300) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [BranchHolidays] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Date] date NOT NULL,
        [Description] nvarchar(200) NOT NULL,
        CONSTRAINT [PK_BranchHolidays] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_BranchHolidays_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_BranchHolidays_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [BranchSettings] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RemindersEnabled] bit NOT NULL,
        [Birthday] bit NOT NULL,
        [Anniversary] bit NOT NULL,
        [Appointments] bit NOT NULL,
        [PendingPayments] bit NOT NULL,
        [PackageExpiry] bit NOT NULL,
        [RedeemPoints] int NOT NULL,
        [RedeemPrice] decimal(19,4) NOT NULL,
        [MaximumRedeemPoints] int NOT NULL,
        CONSTRAINT [PK_BranchSettings] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_BranchSettings_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_BranchSettings_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [Coupons] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Code] nvarchar(40) NOT NULL,
        [Discount] decimal(19,4) NOT NULL,
        [DiscountType] nvarchar(10) NOT NULL,
        [MinimumBillAmount] decimal(19,4) NOT NULL,
        [MaximumDiscountAmount] decimal(19,4) NOT NULL,
        [CouponsPerUser] int NOT NULL,
        [ValidUntil] date NOT NULL,
        [RewardPoints] int NOT NULL,
        CONSTRAINT [PK_Coupons] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Coupons_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Coupons_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [Memberships] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(120) NOT NULL,
        [NormalizedName] nvarchar(120) NOT NULL,
        [Price] decimal(19,4) NOT NULL,
        [DurationDays] int NOT NULL,
        [RewardPointsOnPurchase] int NOT NULL,
        [ServiceDiscount] decimal(19,4) NOT NULL,
        [ServiceDiscountType] nvarchar(10) NOT NULL,
        [ProductDiscount] decimal(19,4) NOT NULL,
        [ProductDiscountType] nvarchar(10) NOT NULL,
        [PackageDiscount] decimal(19,4) NOT NULL,
        [PackageDiscountType] nvarchar(10) NOT NULL,
        [RewardPointsBoost] decimal(19,4) NOT NULL,
        [MinimumRewardPoints] int NOT NULL,
        [Condition] nvarchar(3) NOT NULL,
        [MinimumBilledAmount] decimal(19,4) NOT NULL,
        CONSTRAINT [PK_Memberships] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_Memberships_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_Memberships_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [ProviderCommissions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [Percent] decimal(19,4) NOT NULL,
        CONSTRAINT [PK_ProviderCommissions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProviderCommissions_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ProviderCommissions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProviderCommissions_Employees_BranchId_EmployeeId] FOREIGN KEY ([BranchId], [EmployeeId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProviderCommissions_Services_BranchId_ServiceId] FOREIGN KEY ([BranchId], [ServiceId]) REFERENCES [Services] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [ProviderDocuments] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [Kind] nvarchar(10) NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [ContentType] nvarchar(80) NOT NULL,
        [Content] varbinary(max) NOT NULL,
        CONSTRAINT [PK_ProviderDocuments] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProviderDocuments_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ProviderDocuments_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProviderDocuments_Employees_BranchId_EmployeeId] FOREIGN KEY ([BranchId], [EmployeeId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [SalaryEntries] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [EmployeeId] uniqueidentifier NOT NULL,
        [EmployeeName] nvarchar(120) NOT NULL,
        [EmployeeKind] nvarchar(20) NOT NULL,
        [PaidOn] date NOT NULL,
        [SalaryType] nvarchar(20) NOT NULL,
        [Amount] decimal(19,4) NOT NULL,
        [Comments] nvarchar(2000) NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        CONSTRAINT [PK_SalaryEntries] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_SalaryEntries_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_SalaryEntries_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_SalaryEntries_Employees_BranchId_EmployeeId] FOREIGN KEY ([BranchId], [EmployeeId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE TABLE [ServiceReminders] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ServiceId] uniqueidentifier NOT NULL,
        [IntervalDays] int NOT NULL,
        [Message] nvarchar(2000) NOT NULL,
        CONSTRAINT [PK_ServiceReminders] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ServiceReminders_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ServiceReminders_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ServiceReminders_Services_BranchId_ServiceId] FOREIGN KEY ([BranchId], [ServiceId]) REFERENCES [Services] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Employees_AccountUserId] ON [Employees] ([AccountUserId]) WHERE [AccountUserId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BranchHolidays_BranchId_Date] ON [BranchHolidays] ([BranchId], [Date]) WHERE [Date] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_BranchHolidays_BranchId_IsActive] ON [BranchHolidays] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE UNIQUE INDEX [IX_BranchSettings_BranchId] ON [BranchSettings] ([BranchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_BranchSettings_BranchId_IsActive] ON [BranchSettings] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Coupons_BranchId_Code] ON [Coupons] ([BranchId], [Code]) WHERE [Code] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_Coupons_BranchId_IsActive] ON [Coupons] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_Memberships_BranchId_IsActive] ON [Memberships] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Memberships_BranchId_NormalizedName] ON [Memberships] ([BranchId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProviderCommissions_BranchId_EmployeeId_ServiceId] ON [ProviderCommissions] ([BranchId], [EmployeeId], [ServiceId]) WHERE [EmployeeId] IS NOT NULL AND [ServiceId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_ProviderCommissions_BranchId_IsActive] ON [ProviderCommissions] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_ProviderCommissions_BranchId_ServiceId] ON [ProviderCommissions] ([BranchId], [ServiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProviderDocuments_BranchId_EmployeeId_Kind] ON [ProviderDocuments] ([BranchId], [EmployeeId], [Kind]) WHERE [EmployeeId] IS NOT NULL AND [Kind] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_ProviderDocuments_BranchId_IsActive] ON [ProviderDocuments] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_SalaryEntries_BranchId_EmployeeId] ON [SalaryEntries] ([BranchId], [EmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_SalaryEntries_BranchId_IsActive] ON [SalaryEntries] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_SalaryEntries_BranchId_RequestId] ON [SalaryEntries] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    CREATE INDEX [IX_ServiceReminders_BranchId_IsActive] ON [ServiceReminders] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ServiceReminders_BranchId_ServiceId] ON [ServiceReminders] ([BranchId], [ServiceId]) WHERE [ServiceId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    ALTER TABLE [Employees] ADD CONSTRAINT [FK_Employees_AspNetUsers_AccountUserId] FOREIGN KEY ([AccountUserId]) REFERENCES [AspNetUsers] ([Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231053047_ManagementModules'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231053047_ManagementModules', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231054807_ManagementBranchDefaults'
)
BEGIN
    UPDATE [Branches] SET [StartMinute] = 480, [EndMinute] = 1200 WHERE [StartMinute] = 0 AND [EndMinute] = 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231054807_ManagementBranchDefaults'
)
BEGIN
    UPDATE [Branches] SET [SalonName] = 'Salon Workspace' WHERE LTRIM(RTRIM([SalonName])) = ''; 
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231054807_ManagementBranchDefaults'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231054807_ManagementBranchDefaults', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [AssignedEmployeeId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ClientCode] nvarchar(50) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportBatchId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedFirstVisit] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedLastBillAmount] decimal(19,4) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedLastProviders] nvarchar(2000) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedLastServices] nvarchar(4000) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedLastVisit] date NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [ImportedPoints] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [InviteCode] nvarchar(80) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [SourceMetadataJson] nvarchar(max) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [SourceRecordId] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD [SourceSystem] nvarchar(80) NOT NULL DEFAULT N'salon-workspace';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    CREATE TABLE [ClientImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [CommitRequestId] uniqueidentifier NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [ImportedCount] int NOT NULL,
        CONSTRAINT [PK_ClientImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ClientImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ClientImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    CREATE INDEX [IX_Clients_BranchId_AssignedEmployeeId] ON [Clients] ([BranchId], [AssignedEmployeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_BranchId_ClientCode] ON [Clients] ([BranchId], [ClientCode]) WHERE [ClientCode] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    CREATE INDEX [IX_Clients_BranchId_ImportBatchId] ON [Clients] ([BranchId], [ImportBatchId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_BranchId_InviteCode] ON [Clients] ([BranchId], [InviteCode]) WHERE [InviteCode] <> ''''');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Clients_BranchId_SourceSystem_SourceRecordId] ON [Clients] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ClientImportBatches_BranchId_CommitRequestId] ON [ClientImportBatches] ([BranchId], [CommitRequestId]) WHERE [CommitRequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    CREATE INDEX [IX_ClientImportBatches_BranchId_IsActive] ON [ClientImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD CONSTRAINT [FK_Clients_ClientImportBatches_BranchId_ImportBatchId] FOREIGN KEY ([BranchId], [ImportBatchId]) REFERENCES [ClientImportBatches] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    ALTER TABLE [Clients] ADD CONSTRAINT [FK_Clients_Employees_BranchId_AssignedEmployeeId] FOREIGN KEY ([BranchId], [AssignedEmployeeId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231063757_ClientDirectory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231063757_ClientDirectory', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231064236_ClientIdentityDefaults'
)
BEGIN
    UPDATE [Clients] SET [ClientCode] = 'CL-' + LOWER(REPLACE(CONVERT(varchar(36), [Id]), '-', '')) WHERE [ClientCode] = '';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231064236_ClientIdentityDefaults'
)
BEGIN
    UPDATE [Clients] SET [InviteCode] = 'IN-' + LOWER(REPLACE(CONVERT(varchar(36), [Id]), '-', '')) WHERE [InviteCode] = '';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231064236_ClientIdentityDefaults'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231064236_ClientIdentityDefaults', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    DECLARE @var2 nvarchar(max);
    SELECT @var2 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[InvoiceLines]') AND [c].[name] = N'ServiceId';
    IF @var2 IS NOT NULL EXEC(N'ALTER TABLE [InvoiceLines] DROP CONSTRAINT ' + @var2 + ';');
    ALTER TABLE [InvoiceLines] ALTER COLUMN [ServiceId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    DECLARE @var3 nvarchar(max);
    SELECT @var3 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[InvoiceLines]') AND [c].[name] = N'Description';
    IF @var3 IS NOT NULL EXEC(N'ALTER TABLE [InvoiceLines] DROP CONSTRAINT ' + @var3 + ';');
    ALTER TABLE [InvoiceLines] ALTER COLUMN [Description] nvarchar(300) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    ALTER TABLE [InvoiceLines] ADD [ProductId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE TABLE [StockImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [RequestId] uniqueidentifier NULL,
        [ImportedCount] int NOT NULL,
        CONSTRAINT [PK_StockImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE TABLE [StockProducts] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(300) NOT NULL,
        [NormalizedName] nvarchar(300) NOT NULL,
        [PackSize] decimal(19,6) NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [SalePriceMinor] bigint NOT NULL,
        CONSTRAINT [PK_StockProducts] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockProducts_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockProducts_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE TABLE [StockLots] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [LotNumber] nvarchar(100) NOT NULL,
        [ExpiresOn] date NULL,
        [OpeningMilliunits] bigint NOT NULL,
        [RemainingMilliunits] bigint NOT NULL,
        [PurchasePriceMinor] bigint NULL,
        [SourceSystem] nvarchar(80) NOT NULL,
        [SourceId] nvarchar(200) NOT NULL,
        [ImportFingerprint] nvarchar(64) NOT NULL,
        [SourceMetadataJson] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_StockLots] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockLots_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockLots_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockLots_StockProducts_BranchId_ProductId] FOREIGN KEY ([BranchId], [ProductId]) REFERENCES [StockProducts] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE TABLE [StockMovements] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [LotId] uniqueidentifier NOT NULL,
        [DeltaMilliunits] bigint NOT NULL,
        [Kind] nvarchar(40) NOT NULL,
        [Reference] nvarchar(200) NOT NULL,
        [Party] nvarchar(200) NOT NULL,
        [InvoiceId] uniqueidentifier NULL,
        CONSTRAINT [PK_StockMovements] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockMovements_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockMovements_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockMovements_Invoices_BranchId_InvoiceId] FOREIGN KEY ([BranchId], [InvoiceId]) REFERENCES [Invoices] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockMovements_StockLots_BranchId_LotId] FOREIGN KEY ([BranchId], [LotId]) REFERENCES [StockLots] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_InvoiceLines_BranchId_ProductId] ON [InvoiceLines] ([BranchId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockImportBatches_BranchId_IsActive] ON [StockImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockImportBatches_BranchId_RequestId] ON [StockImportBatches] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockLots_BranchId_IsActive] ON [StockLots] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockLots_BranchId_ProductId_ExpiresOn] ON [StockLots] ([BranchId], [ProductId], [ExpiresOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockLots_BranchId_SourceSystem_SourceId] ON [StockLots] ([BranchId], [SourceSystem], [SourceId]) WHERE [SourceSystem] IS NOT NULL AND [SourceId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BranchId_InvoiceId] ON [StockMovements] ([BranchId], [InvoiceId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BranchId_IsActive] ON [StockMovements] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BranchId_LotId_CreatedAtUtc] ON [StockMovements] ([BranchId], [LotId], [CreatedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    CREATE INDEX [IX_StockProducts_BranchId_IsActive] ON [StockProducts] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockProducts_BranchId_NormalizedName] ON [StockProducts] ([BranchId], [NormalizedName]) WHERE [NormalizedName] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    ALTER TABLE [InvoiceLines] ADD CONSTRAINT [FK_InvoiceLines_StockProducts_BranchId_ProductId] FOREIGN KEY ([BranchId], [ProductId]) REFERENCES [StockProducts] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231104014_StockInventory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231104014_StockInventory', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    DECLARE @var4 nvarchar(max);
    SELECT @var4 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[StockProducts]') AND [c].[name] = N'PackSize';
    IF @var4 IS NOT NULL EXEC(N'ALTER TABLE [StockProducts] DROP CONSTRAINT ' + @var4 + ';');
    ALTER TABLE [StockProducts] ALTER COLUMN [PackSize] decimal(28,12) NOT NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    ALTER TABLE [StockLots] ADD [OpeningQuantity] decimal(28,12) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    ALTER TABLE [StockLots] ADD [RemainingQuantity] decimal(28,12) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    ALTER TABLE [StockMovements] ADD [DeltaQuantity] decimal(28,12) NOT NULL DEFAULT 0.0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    UPDATE [StockLots] SET [OpeningQuantity] = CAST([OpeningMilliunits] AS decimal(28,12)) / 1000;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    UPDATE [StockLots] SET [RemainingQuantity] = CAST([RemainingMilliunits] AS decimal(28,12)) / 1000;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    UPDATE [StockMovements] SET [DeltaQuantity] = CAST([DeltaMilliunits] AS decimal(28,12)) / 1000;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    DECLARE @var5 nvarchar(max);
    SELECT @var5 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[StockLots]') AND [c].[name] = N'OpeningMilliunits';
    IF @var5 IS NOT NULL EXEC(N'ALTER TABLE [StockLots] DROP CONSTRAINT ' + @var5 + ';');
    ALTER TABLE [StockLots] DROP COLUMN [OpeningMilliunits];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    DECLARE @var6 nvarchar(max);
    SELECT @var6 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[StockLots]') AND [c].[name] = N'RemainingMilliunits';
    IF @var6 IS NOT NULL EXEC(N'ALTER TABLE [StockLots] DROP CONSTRAINT ' + @var6 + ';');
    ALTER TABLE [StockLots] DROP COLUMN [RemainingMilliunits];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    DECLARE @var7 nvarchar(max);
    SELECT @var7 = QUOTENAME(OBJECT_NAME([c].[default_object_id]))
    FROM [sys].[columns] [c]
    WHERE [c].[object_id] = OBJECT_ID(N'[StockMovements]') AND [c].[name] = N'DeltaMilliunits';
    IF @var7 IS NOT NULL EXEC(N'ALTER TABLE [StockMovements] DROP CONSTRAINT ' + @var7 + ';');
    ALTER TABLE [StockMovements] DROP COLUMN [DeltaMilliunits];
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231105705_StockPrecision'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231105705_StockPrecision', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [Barcode] nvarchar(100) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [MrpMinor] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [NormalizedBarcode] nvarchar(100) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [RewardPoints] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [SourceMetadataJson] nvarchar(max) NOT NULL DEFAULT N'{}';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [SourceRecordId] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    ALTER TABLE [StockProducts] ADD [SourceSystem] nvarchar(80) NOT NULL DEFAULT N'salon-workspace';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    CREATE TABLE [ProductImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [RequestId] uniqueidentifier NULL,
        [SavedCount] int NOT NULL,
        CONSTRAINT [PK_ProductImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ProductImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockProducts_BranchId_NormalizedBarcode] ON [StockProducts] ([BranchId], [NormalizedBarcode]) WHERE [NormalizedBarcode] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockProducts_BranchId_SourceSystem_SourceRecordId] ON [StockProducts] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    CREATE INDEX [IX_ProductImportBatches_BranchId_IsActive] ON [ProductImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductImportBatches_BranchId_RequestId] ON [ProductImportBatches] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231112639_ProductCatalogue'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231112639_ProductCatalogue', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    ALTER TABLE [StockMovements] ADD [PurchaseId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    ALTER TABLE [StockLots] ADD [PurchaseLineId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    ALTER TABLE [StockLots] ADD [SalePriceMinor] bigint NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE TABLE [ProductVendors] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [Name] nvarchar(200) NOT NULL,
        [Phone] nvarchar(30) NOT NULL,
        [NormalizedPhone] nvarchar(15) NOT NULL,
        [GstNumber] nvarchar(30) NOT NULL,
        CONSTRAINT [PK_ProductVendors] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductVendors_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ProductVendors_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE TABLE [StockPurchases] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [CreatePayload] nvarchar(max) NOT NULL,
        [VendorId] uniqueidentifier NOT NULL,
        [VendorName] nvarchar(200) NOT NULL,
        [VendorPhone] nvarchar(30) NOT NULL,
        [VendorGstNumber] nvarchar(30) NOT NULL,
        [InvoiceNumber] nvarchar(100) NOT NULL,
        [NormalizedInvoiceNumber] nvarchar(100) NOT NULL,
        [PurchasedOn] date NOT NULL,
        [CurrencyCode] nvarchar(3) NOT NULL,
        [DiscountKind] nvarchar(10) NOT NULL,
        [DiscountValue] decimal(19,2) NOT NULL,
        [TaxPercent] decimal(5,2) NOT NULL,
        [SubtotalMinor] bigint NOT NULL,
        [DiscountMinor] bigint NOT NULL,
        [TaxMinor] bigint NOT NULL,
        [ShippingMinor] bigint NOT NULL,
        [TotalMinor] bigint NOT NULL,
        [PaidMinor] bigint NOT NULL,
        [PaymentMethod] nvarchar(20) NOT NULL,
        [PaymentReference] nvarchar(120) NOT NULL,
        [Notes] nvarchar(2000) NOT NULL,
        [UpdatedProductPrices] bit NOT NULL,
        CONSTRAINT [PK_StockPurchases] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockPurchases_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockPurchases_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockPurchases_ProductVendors_BranchId_VendorId] FOREIGN KEY ([BranchId], [VendorId]) REFERENCES [ProductVendors] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE TABLE [StockPurchaseLines] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [PurchaseId] uniqueidentifier NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [Position] int NOT NULL,
        [ProductName] nvarchar(300) NOT NULL,
        [Volume] decimal(28,12) NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Quantity] decimal(28,12) NOT NULL,
        [MrpMinor] bigint NULL,
        [UnitPriceMinor] bigint NOT NULL,
        [SalePriceMinor] bigint NOT NULL,
        [TotalMinor] bigint NOT NULL,
        [ExpiresOn] date NULL,
        [LotNumber] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_StockPurchaseLines] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_StockPurchaseLines_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_StockPurchaseLines_StockProducts_BranchId_ProductId] FOREIGN KEY ([BranchId], [ProductId]) REFERENCES [StockProducts] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_StockPurchaseLines_StockPurchases_BranchId_PurchaseId] FOREIGN KEY ([BranchId], [PurchaseId]) REFERENCES [StockPurchases] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BranchId_PurchaseId] ON [StockMovements] ([BranchId], [PurchaseId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE INDEX [IX_StockLots_BranchId_PurchaseLineId] ON [StockLots] ([BranchId], [PurchaseLineId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE INDEX [IX_ProductVendors_BranchId_IsActive] ON [ProductVendors] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductVendors_BranchId_NormalizedPhone] ON [ProductVendors] ([BranchId], [NormalizedPhone]) WHERE [NormalizedPhone] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE INDEX [IX_StockPurchaseLines_BranchId_ProductId] ON [StockPurchaseLines] ([BranchId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE UNIQUE INDEX [IX_StockPurchaseLines_BranchId_PurchaseId_Position] ON [StockPurchaseLines] ([BranchId], [PurchaseId], [Position]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    CREATE INDEX [IX_StockPurchases_BranchId_IsActive] ON [StockPurchases] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockPurchases_BranchId_RequestId] ON [StockPurchases] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_StockPurchases_BranchId_VendorId_NormalizedInvoiceNumber] ON [StockPurchases] ([BranchId], [VendorId], [NormalizedInvoiceNumber]) WHERE [VendorId] IS NOT NULL AND [NormalizedInvoiceNumber] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    ALTER TABLE [StockLots] ADD CONSTRAINT [FK_StockLots_StockPurchaseLines_BranchId_PurchaseLineId] FOREIGN KEY ([BranchId], [PurchaseLineId]) REFERENCES [StockPurchaseLines] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    ALTER TABLE [StockMovements] ADD CONSTRAINT [FK_StockMovements_StockPurchases_BranchId_PurchaseId] FOREIGN KEY ([BranchId], [PurchaseId]) REFERENCES [StockPurchases] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261231115836_VendorPurchases'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261231115836_VendorPurchases', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [Address] nvarchar(1000) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [CompanyDetails] nvarchar(4000) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [Email] nvarchar(254) NOT NULL DEFAULT N'';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [SourceMetadataJson] nvarchar(max) NOT NULL DEFAULT N'{}';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [SourceRecordId] nvarchar(200) NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    ALTER TABLE [ProductVendors] ADD [SourceSystem] nvarchar(80) NOT NULL DEFAULT N'salon-workspace';
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    CREATE TABLE [VendorImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [RequestId] uniqueidentifier NULL,
        [SavedCount] int NOT NULL,
        CONSTRAINT [PK_VendorImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_VendorImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_VendorImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductVendors_BranchId_SourceSystem_SourceRecordId] ON [ProductVendors] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    CREATE INDEX [IX_VendorImportBatches_BranchId_IsActive] ON [VendorImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_VendorImportBatches_BranchId_RequestId] ON [VendorImportBatches] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101034023_VendorDirectory'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20270101034023_VendorDirectory', N'11.0.1');
END;

COMMIT;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    ALTER TABLE [StockMovements] ADD [ConsumptionId] uniqueidentifier NULL;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    ALTER TABLE [StockMovements] ADD [ConsumptionRevision] int NOT NULL DEFAULT 0;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE TABLE [ConsumptionImportBatches] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [FileName] nvarchar(150) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        [RowsJson] nvarchar(max) NOT NULL,
        [RequestId] uniqueidentifier NULL,
        [SelectionJson] nvarchar(max) NOT NULL,
        [CommittedAtUtc] datetime2 NULL,
        [ImportedCount] int NOT NULL,
        CONSTRAINT [PK_ConsumptionImportBatches] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ConsumptionImportBatches_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ConsumptionImportBatches_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE TABLE [ConsumptionSubmissions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [RequestId] uniqueidentifier NOT NULL,
        [PayloadJson] nvarchar(max) NOT NULL,
        [RecordIdsJson] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_ConsumptionSubmissions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ConsumptionSubmissions_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ConsumptionSubmissions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE TABLE [ProductConsumptions] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ProductId] uniqueidentifier NOT NULL,
        [ProviderId] uniqueidentifier NULL,
        [ProductName] nvarchar(300) NOT NULL,
        [ProviderName] nvarchar(120) NOT NULL,
        [ProviderCode] nvarchar(30) NOT NULL,
        [PackSize] decimal(28,12) NOT NULL,
        [Unit] nvarchar(20) NOT NULL,
        [Quantity] decimal(28,12) NOT NULL,
        [QuantityKind] nvarchar(20) NOT NULL,
        [PackQuantity] decimal(28,12) NOT NULL,
        [ConsumedAtUtc] datetime2 NOT NULL,
        [Remarks] nvarchar(2000) NOT NULL,
        [AssignedBy] nvarchar(200) NOT NULL,
        [RecordedByUserId] nvarchar(450) NOT NULL,
        [Revision] int NOT NULL,
        [ChangeReason] nvarchar(500) NOT NULL,
        [SourceSystem] nvarchar(80) NOT NULL,
        [SourceRecordId] nvarchar(200) NULL,
        [SourceMetadataJson] nvarchar(max) NOT NULL,
        [ImportFingerprint] nvarchar(64) NOT NULL,
        CONSTRAINT [PK_ProductConsumptions] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ProductConsumptions_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ProductConsumptions_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductConsumptions_Employees_BranchId_ProviderId] FOREIGN KEY ([BranchId], [ProviderId]) REFERENCES [Employees] ([BranchId], [Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ProductConsumptions_StockProducts_BranchId_ProductId] FOREIGN KEY ([BranchId], [ProductId]) REFERENCES [StockProducts] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE TABLE [ConsumptionChanges] (
        [Id] uniqueidentifier NOT NULL,
        [BranchId] uniqueidentifier NOT NULL,
        [Version] uniqueidentifier NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAtUtc] datetime2 NOT NULL,
        [UpdatedAtUtc] datetime2 NOT NULL,
        [ConsumptionId] uniqueidentifier NOT NULL,
        [Revision] int NOT NULL,
        [SnapshotJson] nvarchar(max) NOT NULL,
        [Reason] nvarchar(500) NOT NULL,
        [UserId] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_ConsumptionChanges] PRIMARY KEY ([Id]),
        CONSTRAINT [AK_ConsumptionChanges_BranchId_Id] UNIQUE ([BranchId], [Id]),
        CONSTRAINT [FK_ConsumptionChanges_Branches_BranchId] FOREIGN KEY ([BranchId]) REFERENCES [Branches] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ConsumptionChanges_ProductConsumptions_BranchId_ConsumptionId] FOREIGN KEY ([BranchId], [ConsumptionId]) REFERENCES [ProductConsumptions] ([BranchId], [Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_StockMovements_BranchId_ConsumptionId] ON [StockMovements] ([BranchId], [ConsumptionId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ConsumptionChanges_BranchId_ConsumptionId_Revision] ON [ConsumptionChanges] ([BranchId], [ConsumptionId], [Revision]) WHERE [ConsumptionId] IS NOT NULL AND [Revision] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ConsumptionChanges_BranchId_IsActive] ON [ConsumptionChanges] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ConsumptionImportBatches_BranchId_IsActive] ON [ConsumptionImportBatches] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ConsumptionImportBatches_BranchId_RequestId] ON [ConsumptionImportBatches] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ConsumptionSubmissions_BranchId_IsActive] ON [ConsumptionSubmissions] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ConsumptionSubmissions_BranchId_RequestId] ON [ConsumptionSubmissions] ([BranchId], [RequestId]) WHERE [RequestId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ProductConsumptions_BranchId_ConsumedAtUtc] ON [ProductConsumptions] ([BranchId], [ConsumedAtUtc]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ProductConsumptions_BranchId_IsActive] ON [ProductConsumptions] ([BranchId], [IsActive]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ProductConsumptions_BranchId_ProductId] ON [ProductConsumptions] ([BranchId], [ProductId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    CREATE INDEX [IX_ProductConsumptions_BranchId_ProviderId] ON [ProductConsumptions] ([BranchId], [ProviderId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_ProductConsumptions_BranchId_SourceSystem_SourceRecordId] ON [ProductConsumptions] ([BranchId], [SourceSystem], [SourceRecordId]) WHERE [SourceRecordId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    ALTER TABLE [StockMovements] ADD CONSTRAINT [FK_StockMovements_ProductConsumptions_BranchId_ConsumptionId] FOREIGN KEY ([BranchId], [ConsumptionId]) REFERENCES [ProductConsumptions] ([BranchId], [Id]) ON DELETE NO ACTION;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20270101045039_ProductConsumption'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20270101045039_ProductConsumption', N'11.0.1');
END;

COMMIT;
GO


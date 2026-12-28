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


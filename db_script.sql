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
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] uniqueidentifier NOT NULL,
        [EntityName] nvarchar(max) NOT NULL,
        [EntityId] uniqueidentifier NOT NULL,
        [Action] nvarchar(max) NOT NULL,
        [PerformedByUserId] uniqueidentifier NULL,
        [Details] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] uniqueidentifier NOT NULL,
        [FullName] nvarchar(150) NOT NULL,
        [Email] nvarchar(200) NOT NULL,
        [IsActive] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [InstagramAccounts] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Username] nvarchar(150) NOT NULL,
        [ExternalId] nvarchar(200) NOT NULL,
        [AccessTokenToken] nvarchar(500) NULL,
        [AccessTokenExpiresAtUtc] datetime2 NULL,
        [IsVerified] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_InstagramAccounts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InstagramAccounts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [Notifications] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [Title] nvarchar(max) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [Channel] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [SentAt] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_Notifications] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Notifications_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [ActionRequests] (
        [Id] uniqueidentifier NOT NULL,
        [UserId] uniqueidentifier NOT NULL,
        [InstagramAccountId] uniqueidentifier NOT NULL,
        [ActionType] nvarchar(100) NOT NULL,
        [Payload] nvarchar(max) NOT NULL,
        [Status] int NOT NULL,
        [RequestedAtUtc] datetime2 NOT NULL,
        [ExpiresAtUtc] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_ActionRequests] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionRequests_InstagramAccounts_InstagramAccountId] FOREIGN KEY ([InstagramAccountId]) REFERENCES [InstagramAccounts] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_ActionRequests_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [PostDrafts] (
        [Id] uniqueidentifier NOT NULL,
        [InstagramAccountId] uniqueidentifier NOT NULL,
        [Caption] nvarchar(max) NOT NULL,
        [MediaUrl] nvarchar(max) NULL,
        [ScheduledAt] datetime2 NULL,
        [Status] int NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_PostDrafts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PostDrafts_InstagramAccounts_InstagramAccountId] FOREIGN KEY ([InstagramAccountId]) REFERENCES [InstagramAccounts] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [ActionExecutions] (
        [Id] uniqueidentifier NOT NULL,
        [ActionRequestId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [StartedAtUtc] datetime2 NULL,
        [CompletedAtUtc] datetime2 NULL,
        [Details] nvarchar(2000) NULL,
        [ActionRequestId1] uniqueidentifier NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_ActionExecutions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ActionExecutions_ActionRequests_ActionRequestId] FOREIGN KEY ([ActionRequestId]) REFERENCES [ActionRequests] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_ActionExecutions_ActionRequests_ActionRequestId1] FOREIGN KEY ([ActionRequestId1]) REFERENCES [ActionRequests] ([Id])
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE TABLE [ApprovalDecisions] (
        [Id] uniqueidentifier NOT NULL,
        [ActionRequestId] uniqueidentifier NOT NULL,
        [ApproverId] uniqueidentifier NOT NULL,
        [Status] int NOT NULL,
        [Comments] nvarchar(1000) NOT NULL,
        [DecidedAtUtc] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_ApprovalDecisions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ApprovalDecisions_ActionRequests_ActionRequestId] FOREIGN KEY ([ActionRequestId]) REFERENCES [ActionRequests] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ActionExecutions_ActionRequestId] ON [ActionExecutions] ([ActionRequestId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ActionExecutions_ActionRequestId1] ON [ActionExecutions] ([ActionRequestId1]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ActionRequests_InstagramAccountId] ON [ActionRequests] ([InstagramAccountId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ActionRequests_UserId] ON [ActionRequests] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_ApprovalDecisions_ActionRequestId] ON [ApprovalDecisions] ([ActionRequestId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_InstagramAccounts_UserId] ON [InstagramAccounts] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Notifications_UserId] ON [Notifications] ([UserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_PostDrafts_InstagramAccountId] ON [PostDrafts] ([InstagramAccountId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260402184827_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260402184827_InitialCreate', N'8.0.3');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    CREATE TABLE [PublishedPosts] (
        [Id] uniqueidentifier NOT NULL,
        [ActionRequestId] uniqueidentifier NOT NULL,
        [InstagramAccountId] uniqueidentifier NOT NULL,
        [Caption] nvarchar(max) NOT NULL,
        [MediaUrl] nvarchar(500) NULL,
        [ExternalMediaId] nvarchar(200) NULL,
        [Permalink] nvarchar(500) NULL,
        [MediaType] int NOT NULL,
        [PublishedAtUtc] datetime2 NOT NULL,
        [LastMetricsSyncAtUtc] datetime2 NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_PublishedPosts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PublishedPosts_ActionRequests_ActionRequestId] FOREIGN KEY ([ActionRequestId]) REFERENCES [ActionRequests] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_PublishedPosts_InstagramAccounts_InstagramAccountId] FOREIGN KEY ([InstagramAccountId]) REFERENCES [InstagramAccounts] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    CREATE TABLE [PublishedPostMetrics] (
        [Id] uniqueidentifier NOT NULL,
        [PublishedPostId] uniqueidentifier NOT NULL,
        [MetricKey] nvarchar(100) NOT NULL,
        [MetricLabel] nvarchar(150) NOT NULL,
        [MetricValue] decimal(18,2) NOT NULL,
        [Unit] nvarchar(20) NULL,
        [Source] nvarchar(100) NULL,
        [CollectedAtUtc] datetime2 NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_PublishedPostMetrics] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_PublishedPostMetrics_PublishedPosts_PublishedPostId] FOREIGN KEY ([PublishedPostId]) REFERENCES [PublishedPosts] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    CREATE INDEX [IX_PublishedPostMetrics_PublishedPostId] ON [PublishedPostMetrics] ([PublishedPostId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    CREATE UNIQUE INDEX [IX_PublishedPosts_ActionRequestId] ON [PublishedPosts] ([ActionRequestId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    CREATE INDEX [IX_PublishedPosts_InstagramAccountId] ON [PublishedPosts] ([InstagramAccountId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403184851_AddPublishedPostsAndMetrics'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260403184851_AddPublishedPostsAndMetrics', N'8.0.3');
END;
GO

COMMIT;
GO

BEGIN TRANSACTION;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    ALTER TABLE [ActionExecutions] DROP CONSTRAINT [FK_ActionExecutions_ActionRequests_ActionRequestId1];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    DROP INDEX [IX_ActionExecutions_ActionRequestId1] ON [ActionExecutions];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    DECLARE @var0 sysname;
    SELECT @var0 = [d].[name]
    FROM [sys].[default_constraints] [d]
    INNER JOIN [sys].[columns] [c] ON [d].[parent_column_id] = [c].[column_id] AND [d].[parent_object_id] = [c].[object_id]
    WHERE ([d].[parent_object_id] = OBJECT_ID(N'[ActionExecutions]') AND [c].[name] = N'ActionRequestId1');
    IF @var0 IS NOT NULL EXEC(N'ALTER TABLE [ActionExecutions] DROP CONSTRAINT [' + @var0 + '];');
    ALTER TABLE [ActionExecutions] DROP COLUMN [ActionRequestId1];
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    CREATE TABLE [InstagramConversations] (
        [Id] uniqueidentifier NOT NULL,
        [InstagramAccountId] uniqueidentifier NOT NULL,
        [ExternalUserId] nvarchar(200) NOT NULL,
        [DisplayName] nvarchar(200) NOT NULL,
        [LastMessagePreview] nvarchar(500) NULL,
        [LastMessageAtUtc] datetime2 NOT NULL,
        [UnreadCount] int NOT NULL,
        [IsArchived] bit NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_InstagramConversations] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InstagramConversations_InstagramAccounts_InstagramAccountId] FOREIGN KEY ([InstagramAccountId]) REFERENCES [InstagramAccounts] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    CREATE TABLE [InstagramDirectMessages] (
        [Id] uniqueidentifier NOT NULL,
        [InstagramConversationId] uniqueidentifier NOT NULL,
        [Direction] int NOT NULL,
        [ExternalMessageId] nvarchar(200) NOT NULL,
        [Body] nvarchar(max) NOT NULL,
        [SentAtUtc] datetime2 NOT NULL,
        [IsRead] bit NOT NULL,
        [RawPayload] nvarchar(max) NULL,
        [CreatedAt] datetime2 NOT NULL,
        [UpdatedAt] datetime2 NULL,
        CONSTRAINT [PK_InstagramDirectMessages] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_InstagramDirectMessages_InstagramConversations_InstagramConversationId] FOREIGN KEY ([InstagramConversationId]) REFERENCES [InstagramConversations] ([Id]) ON DELETE CASCADE
    );
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    CREATE UNIQUE INDEX [IX_InstagramConversations_InstagramAccountId_ExternalUserId] ON [InstagramConversations] ([InstagramAccountId], [ExternalUserId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    CREATE INDEX [IX_InstagramDirectMessages_InstagramConversationId] ON [InstagramDirectMessages] ([InstagramConversationId]);
END;
GO

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20260403202136_AddInstagramChat'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20260403202136_AddInstagramChat', N'8.0.3');
END;
GO

COMMIT;
GO


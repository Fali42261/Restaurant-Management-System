/* Staff Management - uses INT UserId and RoleId from the current swapDigitDb schema. */
CREATE OR ALTER PROCEDURE dbo.usp_Staff_ListPaged
    @PageNumber INT = 1,
    @PageSize INT = 25,
    @Search NVARCHAR(150) = NULL,
    @RestaurantId INT,
    @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET @PageNumber = CASE WHEN @PageNumber < 1 THEN 1 ELSE @PageNumber END;
    SET @PageSize = CASE WHEN @PageSize < 1 THEN 25 WHEN @PageSize > 101 THEN 101 ELSE @PageSize END;

    SELECT U.UserId, U.FullName, U.Email, U.MobileNumber, R.RoleName AS Role, U.IsActive
    FROM dbo.Users U
    INNER JOIN dbo.UserRestaurants UR ON UR.UserId = U.UserId
        AND UR.RestaurantId = @RestaurantId AND UR.IsDeleted = 0
    INNER JOIN dbo.Roles R ON R.RoleId = UR.RoleId AND R.IsDeleted = 0
    WHERE U.IsDeleted = 0
      AND R.RoleName IN (N'Manager', N'Staff')
      AND (@ActorRole = N'Owner' OR R.RoleName = N'Staff')
      AND (@Search IS NULL OR U.FullName LIKE N'%' + @Search + N'%'
           OR U.Email LIKE N'%' + @Search + N'%' OR U.MobileNumber LIKE N'%' + @Search + N'%')
    ORDER BY U.FullName, U.UserId
    OFFSET (@PageNumber - 1) * @PageSize ROWS FETCH NEXT @PageSize ROWS ONLY;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Create
    @FullName NVARCHAR(150), @Email NVARCHAR(256), @MobileNumber NVARCHAR(25),
    @PasswordHash NVARCHAR(500), @RoleName NVARCHAR(60), @RestaurantId INT, @CreatedBy INT
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @RoleId INT, @UserId INT;
    SELECT @RoleId = RoleId FROM dbo.Roles WHERE RoleName = @RoleName AND IsDeleted = 0;
    IF @RoleId IS NULL OR @RoleName NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 3 AS ResultCode; RETURN; END;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE IsDeleted = 0 AND
        (Email = @Email OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)))
    BEGIN SELECT 2 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    INSERT dbo.Users(FullName, Email, MobileNumber, PasswordHash, IsEmailVerified,
        IsActive, CreatedBy, CreatedDate, IsDeleted)
    VALUES(@FullName, @Email, @MobileNumber, @PasswordHash, 0, 1, @CreatedBy, SYSUTCDATETIME(), 0);
    SET @UserId = CONVERT(INT, SCOPE_IDENTITY());

    INSERT dbo.UserRestaurants(UserId, RestaurantId, RoleId, IsDefaultRestaurant,
        JoinedDate, CreatedBy, CreatedDate, IsDeleted)
    VALUES(@UserId, @RestaurantId, @RoleId, 0, SYSUTCDATETIME(), @CreatedBy, SYSUTCDATETIME(), 0);
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode, @UserId AS UserId;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Update
    @UserId INT, @FullName NVARCHAR(150), @Email NVARCHAR(256), @MobileNumber NVARCHAR(25),
    @RoleName NVARCHAR(60), @IsActive BIT, @RestaurantId INT, @UpdatedBy INT, @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    SET XACT_ABORT ON;
    DECLARE @RoleId INT, @TargetRole NVARCHAR(60);
    SELECT @RoleId = RoleId FROM dbo.Roles WHERE RoleName = @RoleName AND IsDeleted = 0;
    SELECT @TargetRole = R.RoleName
    FROM dbo.UserRestaurants UR
    INNER JOIN dbo.Roles R ON R.RoleId = UR.RoleId AND R.IsDeleted = 0
    WHERE UR.UserId = @UserId AND UR.RestaurantId = @RestaurantId AND UR.IsDeleted = 0;

    IF @TargetRole IS NULL OR @TargetRole NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 0 AS ResultCode; RETURN; END;
    IF @RoleId IS NULL OR @RoleName NOT IN (N'Manager', N'Staff')
       OR (@ActorRole = N'Manager' AND (@TargetRole <> N'Staff' OR @RoleName <> N'Staff'))
    BEGIN SELECT 3 AS ResultCode; RETURN; END;
    IF EXISTS (SELECT 1 FROM dbo.Users WHERE UserId <> @UserId AND IsDeleted = 0 AND
        (Email = @Email OR (@MobileNumber IS NOT NULL AND MobileNumber = @MobileNumber)))
    BEGIN SELECT 2 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    UPDATE dbo.Users SET FullName=@FullName, Email=@Email, MobileNumber=@MobileNumber,
        IsActive=@IsActive, UpdatedBy=@UpdatedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND IsDeleted=0;

    UPDATE dbo.UserRestaurants SET RoleId=@RoleId, UpdatedBy=@UpdatedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND RestaurantId=@RestaurantId AND IsDeleted=0;
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode;
END;
GO

CREATE OR ALTER PROCEDURE dbo.usp_Staff_Delete
    @UserId INT, @RestaurantId INT, @DeletedBy INT, @ActorRole NVARCHAR(30)
AS
BEGIN
    SET NOCOUNT ON;
    DECLARE @TargetRole NVARCHAR(60);
    SELECT @TargetRole=R.RoleName
    FROM dbo.UserRestaurants UR
    INNER JOIN dbo.Roles R ON R.RoleId=UR.RoleId AND R.IsDeleted=0
    WHERE UR.UserId=@UserId AND UR.RestaurantId=@RestaurantId AND UR.IsDeleted=0;

    IF @TargetRole IS NULL OR @TargetRole NOT IN (N'Manager', N'Staff')
    BEGIN SELECT 0 AS ResultCode; RETURN; END;
    IF @ActorRole=N'Manager' AND @TargetRole<>N'Staff'
    BEGIN SELECT 3 AS ResultCode; RETURN; END;

    BEGIN TRANSACTION;
    UPDATE dbo.UserRestaurants SET IsDeleted=1, DeletedBy=@DeletedBy, DeletedDate=SYSUTCDATETIME(),
        UpdatedBy=@DeletedBy, UpdatedDate=SYSUTCDATETIME()
    WHERE UserId=@UserId AND RestaurantId=@RestaurantId AND IsDeleted=0;

    IF NOT EXISTS (SELECT 1 FROM dbo.UserRestaurants WHERE UserId=@UserId AND IsDeleted=0)
        UPDATE dbo.Users SET IsActive=0, UpdatedBy=@DeletedBy, UpdatedDate=SYSUTCDATETIME()
        WHERE UserId=@UserId;
    COMMIT TRANSACTION;
    SELECT 1 AS ResultCode;
END;
GO

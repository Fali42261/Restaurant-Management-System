using System.Data;
using Microsoft.Data.SqlClient;
using SwapDigit.Application.Abstractions.Persistence;

namespace SwapDigit.Infrastructure.Repositories;

public sealed class SqlOwnerAccountRepository(IUnitOfWork unitOfWork) : IOwnerAccountRepository
{
    public async Task CreateAsync(OwnerAccount owner, CancellationToken cancellationToken = default)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Owner_Register";
        Add(command, "@OwnerId", DbType.Guid, owner.OwnerId);
        Add(command, "@FullName", DbType.String, owner.FullName, 150);
        Add(command, "@Email", DbType.String, owner.Email, 256);
        Add(command, "@NormalizedEmail", DbType.String, owner.NormalizedEmail, 256);
        Add(command, "@MobileNumber", DbType.String, owner.MobileNumber, 20);
        Add(command, "@NormalizedMobileNumber", DbType.String, owner.NormalizedMobileNumber, 20);
        Add(command, "@PasswordHash", DbType.String, owner.PasswordHash, 500);
        await unitOfWork.OpenAsync(cancellationToken);
        try { await command.ExecuteNonQueryAsync(cancellationToken); }
        catch (SqlException ex) when (ex.Number is 2601 or 2627 or 50001)
        {
            throw new OwnerAlreadyExistsException("An account with this email or mobile number already exists.", ex);
        }
    }

    public Task<OwnerAccount?> GetByIdentifierAsync(string normalizedIdentifier, CancellationToken cancellationToken = default) =>
        ReadSingleAsync("dbo.usp_Owner_GetByIdentifier", "@Identifier", normalizedIdentifier, cancellationToken);

    public Task<OwnerAccount?> GetByIdAsync(Guid ownerId, CancellationToken cancellationToken = default) =>
        ReadSingleAsync("dbo.usp_Owner_GetById", "@OwnerId", ownerId, cancellationToken);

    public Task UpdatePasswordAsync(Guid ownerId, string passwordHash, CancellationToken cancellationToken = default) =>
        ExecuteOwnerProcedureAsync("dbo.usp_Owner_UpdatePassword", ownerId, "@PasswordHash", passwordHash, DbType.String, 500, cancellationToken);

    public async Task RevokeSessionsAsync(Guid ownerId, CancellationToken cancellationToken = default)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = "dbo.usp_Owner_RevokeSessions";
        Add(command, "@OwnerId", DbType.Guid, ownerId);
        await unitOfWork.OpenAsync(cancellationToken);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task ExecuteOwnerProcedureAsync(string procedure, Guid ownerId, string parameterName,
        object value, DbType type, int size, CancellationToken cancellationToken)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = procedure;
        Add(command, "@OwnerId", DbType.Guid, ownerId);
        Add(command, parameterName, type, value, size);
        await unitOfWork.OpenAsync(cancellationToken);
        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    private async Task<OwnerAccount?> ReadSingleAsync(string procedure, string parameterName, object value, CancellationToken cancellationToken)
    {
        await using var command = unitOfWork.Connection.CreateCommand();
        command.CommandType = CommandType.StoredProcedure;
        command.CommandText = procedure;
        Add(command, parameterName, value is Guid ? DbType.Guid : DbType.String, value, value is string ? 300 : 0);
        await unitOfWork.OpenAsync(cancellationToken);
        await using var reader = await command.ExecuteReaderAsync(CommandBehavior.SingleRow, cancellationToken);
        if (!await reader.ReadAsync(cancellationToken)) return null;
        return new OwnerAccount(
            reader.GetGuid(reader.GetOrdinal("OwnerId")),
            reader.GetString(reader.GetOrdinal("FullName")),
            reader.GetString(reader.GetOrdinal("Email")),
            reader.GetString(reader.GetOrdinal("NormalizedEmail")),
            reader.GetString(reader.GetOrdinal("MobileNumber")),
            reader.GetString(reader.GetOrdinal("NormalizedMobileNumber")),
            reader.GetString(reader.GetOrdinal("PasswordHash")),
            reader.GetBoolean(reader.GetOrdinal("IsActive")),
            reader.GetInt32(reader.GetOrdinal("TokenVersion")));
    }

    private static void Add(System.Data.Common.DbCommand command, string name, DbType type, object value, int size = 0)
    {
        var parameter = command.CreateParameter();
        parameter.ParameterName = name;
        parameter.DbType = type;
        parameter.Value = value;
        if (size != 0) parameter.Size = size;
        command.Parameters.Add(parameter);
    }
}

public sealed class OwnerAlreadyExistsException(string message, Exception innerException) : Exception(message, innerException);
using FluentValidation;
using HeroSavings.Application.Abstractions;
using HeroSavings.Application.Common;
using HeroSavings.Application.Validation;
using HeroSavings.Domain.Entities;

namespace HeroSavings.Application.MovementTypes;

public sealed class MovementTypeService : IMovementTypeService
{
    private readonly IMovementTypeRepository _movementTypes;
    private readonly ITransactionRepository _transactions;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateMovementTypeRequest> _createValidator;
    private readonly IValidator<UpdateMovementTypeRequest> _updateValidator;

    public MovementTypeService(
        IMovementTypeRepository movementTypes,
        ITransactionRepository transactions,
        IUnitOfWork unitOfWork,
        IValidator<CreateMovementTypeRequest> createValidator,
        IValidator<UpdateMovementTypeRequest> updateValidator)
    {
        _movementTypes = movementTypes;
        _transactions = transactions;
        _unitOfWork = unitOfWork;
        _createValidator = createValidator;
        _updateValidator = updateValidator;
    }

    public async Task<MovementTypeResponse> CreateAsync(CreateMovementTypeRequest request, CancellationToken cancellationToken)
    {
        await _createValidator.ValidateAndThrowAppExceptionAsync(request, cancellationToken);

        if (await _movementTypes.ExistsByNameAndDirectionAsync(request.Name, request.Direction, exceptId: null, cancellationToken))
        {
            throw new ConflictException("A movement type with the same name and direction already exists.");
        }

        MovementType movementType = MovementType.Create(request.Name, request.Direction, BusinessTime.Now());

        await _movementTypes.AddAsync(movementType, cancellationToken);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(movementType);
    }

    public async Task<MovementTypeResponse> UpdateAsync(Guid id, UpdateMovementTypeRequest request, CancellationToken cancellationToken)
    {
        await _updateValidator.ValidateAndThrowAppExceptionAsync(request, cancellationToken);

        MovementType movementType = await _movementTypes.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Movement type was not found.");

        if (await _movementTypes.ExistsByNameAndDirectionAsync(request.Name, request.Direction, id, cancellationToken))
        {
            throw new ConflictException("A movement type with the same name and direction already exists.");
        }

        movementType.Update(request.Name, request.Direction);
        await _unitOfWork.SaveChangesAsync(cancellationToken);

        return Map(movementType);
    }

    public async Task DeleteAsync(Guid id, CancellationToken cancellationToken)
    {
        MovementType movementType = await _movementTypes.GetByIdAsync(id, cancellationToken)
            ?? throw new NotFoundException("Movement type was not found.");

        if (await _transactions.ExistsByMovementTypeIdAsync(id, cancellationToken))
        {
            throw new ConflictException("Movement type cannot be deleted because it is used by existing transactions.");
        }

        _movementTypes.Remove(movementType);
        await _unitOfWork.SaveChangesAsync(cancellationToken);
    }

    public async Task<IReadOnlyCollection<MovementTypeResponse>> ListAsync(MovementTypeQuery query, CancellationToken cancellationToken)
    {
        IReadOnlyCollection<MovementType> movementTypes = await _movementTypes.ListAsync(query, cancellationToken);

        return movementTypes
            .Select(Map)
            .ToArray();
    }

    private static MovementTypeResponse Map(MovementType movementType)
    {
        return new MovementTypeResponse(
            movementType.Id,
            movementType.Name,
            movementType.Direction,
            movementType.IsActive,
            movementType.CreatedAt);
    }
}

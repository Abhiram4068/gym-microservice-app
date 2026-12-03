using System;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using FluentValidation;
using GymPlatform.Common.Messaging;
using GymPlatform.Common.Pagination;
using GymPlatform.Common.Responses;
using GymPlatform.Contracts.Events;
using Members.Application.DTOs.Member;
using Members.Application.Interfaces.Repositories;
using Members.Application.Interfaces.Services;
using Members.Domain.Entities;
using Members.Domain.Enums;
using Microsoft.Extensions.Logging;

namespace Members.Application.Services;

public class MemberService : IMemberService
{
    private readonly IMemberRepository _memberRepository;
    private readonly IPlanSummaryRepository _planSummaryRepository;
    private readonly IMembershipRepository _membershipRepository;
    private readonly IUnitOfWork _unitOfWork;
    private readonly IValidator<CreateMemberRequestDto> _validator;
    private readonly IEventBus _eventBus;
    private readonly ILogger<MemberService> _logger;

    public MemberService(
        IMemberRepository memberRepository,
        IPlanSummaryRepository planSummaryRepository,
        IMembershipRepository membershipRepository,
        IUnitOfWork unitOfWork,
        IValidator<CreateMemberRequestDto> validator,
        IEventBus eventBus,
        ILogger<MemberService> logger)
    {
        _memberRepository = memberRepository;
        _planSummaryRepository = planSummaryRepository;
        _membershipRepository = membershipRepository;
        _unitOfWork = unitOfWork;
        _validator = validator;
        _eventBus = eventBus;
        _logger = logger;
    }

    public async Task<ApiResponse<MemberDto>> CreateMemberAsync(
        Guid gymId,
        Guid receptionistId,
        CreateMemberRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var validationResult = await _validator.ValidateAsync(request, cancellationToken);
        if (!validationResult.IsValid)
        {
            var errors = validationResult.Errors.ConvertAll(e => e.ErrorMessage);
            return ApiResponse<MemberDto>.ValidationFail("Validation failed.", errors);
        }

        var plan = await _planSummaryRepository.GetByPlanIdAndGymIdAsync(request.PlanId, gymId, cancellationToken);
        if (plan == null)
        {
            return ApiResponse<MemberDto>.NotFound("The selected membership plan was not found for this gym.");
        }

        if (!plan.IsActive)
        {
            return ApiResponse<MemberDto>.ValidationFail("The selected membership plan is inactive and cannot be assigned.");
        }

        var normalizedEmail = request.Email.Trim().ToLowerInvariant();
        var normalizedPhone = request.PhoneNumber.Trim();

        if (await _memberRepository.ExistsByEmailAsync(gymId, normalizedEmail, cancellationToken))
        {
            return ApiResponse<MemberDto>.Conflict($"A member with email '{request.Email}' is already registered in this gym.");
        }

        if (await _memberRepository.ExistsByPhoneNumberAsync(gymId, normalizedPhone, cancellationToken))
        {
            return ApiResponse<MemberDto>.Conflict($"A member with phone number '{normalizedPhone}' is already registered in this gym.");
        }

        var memberCode = await GenerateUniqueMemberCodeAsync(gymId, cancellationToken);

        var member = new Member
        {
            Id = Guid.NewGuid(),
            GymId = gymId,
            MemberCode = memberCode,
            FirstName = request.FirstName.Trim(),
            LastName = request.LastName.Trim(),
            Email = normalizedEmail,
            PhoneNumber = normalizedPhone,
            DateOfBirth = request.DateOfBirth,
            Gender = request.Gender,
            Address = string.IsNullOrWhiteSpace(request.Address) ? null : request.Address.Trim(),
            EmergencyContactName = string.IsNullOrWhiteSpace(request.EmergencyContactName) ? null : request.EmergencyContactName.Trim(),
            EmergencyContactPhone = string.IsNullOrWhiteSpace(request.EmergencyContactPhone) ? null : request.EmergencyContactPhone.Trim(),
            EmergencyContactRelation = string.IsNullOrWhiteSpace(request.EmergencyContactRelation) ? null : request.EmergencyContactRelation.Trim(),
            JoiningDate = request.JoiningDate ?? DateOnly.FromDateTime(DateTime.UtcNow),
            Status = MemberStatus.Pending,
            CreatedBy = receptionistId,
            CreatedAt = DateTimeOffset.UtcNow
        };

        var membership = Membership.CreatePending(gymId, member.Id, plan, receptionistId);

        await _memberRepository.AddAsync(member, cancellationToken);
        await _membershipRepository.AddAsync(membership, cancellationToken);

        await _eventBus.PublishAsync(
            new MemberRegisteredV1(
                EventId: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                GymId: member.GymId,
                MemberId: member.Id,
                MemberCode: member.MemberCode,
                FullName: $"{member.FirstName} {member.LastName}",
                Email: member.Email,
                PhoneNumber: member.PhoneNumber,
                PlanId: plan.PlanId,
                MembershipId: membership.Id),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation("Member {MemberId} ({MemberCode}) with Membership {MembershipId} (Plan {PlanId}) created for Gym {GymId} by User {UserId}",
            member.Id, member.MemberCode, membership.Id, plan.PlanId, gymId, receptionistId);

        return ApiResponse<MemberDto>.Ok(MapToDto(member, membership), "Member registered successfully.");
    }

    public async Task<ApiResponse<PagedResult<MemberDto>>> GetMembersByGymIdAsync(
        Guid gymId,
        GetMembersRequestDto request,
        CancellationToken cancellationToken = default)
    {
        var (pageNumber, pageSize) = PaginationHelper.Normalize(request.PageNumber, request.PageSize);

        var (members, totalCount) = await _memberRepository.GetPagedByGymIdAsync(
            gymId,
            request.Search,
            request.Gender,
            request.Status,
            request.SortBy,
            request.SortOrder,
            pageNumber,
            pageSize,
            cancellationToken);

        var dtos = members.Select(m => MapToDto(m)).ToList();
        var pagedResult = PagedResult<MemberDto>.Create(dtos, totalCount, pageNumber, pageSize);

        return ApiResponse<PagedResult<MemberDto>>.Ok(pagedResult, "Members retrieved successfully.");
    }

    public async Task<ApiResponse<MemberDto>> GetMemberByIdAsync(
        Guid gymId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        if (gymId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Gym ID must be provided.");
        }

        if (memberId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Member ID must be provided.");
        }

        var member = await _memberRepository.GetByIdAndGymIdAsync(memberId, gymId, cancellationToken);
        if (member == null)
        {
            return ApiResponse<MemberDto>.NotFound("Member not found.");
        }

        return ApiResponse<MemberDto>.Ok(MapToDto(member), "Member retrieved successfully.");
    }

    public async Task<ApiResponse<MemberDto>> ToggleMemberStatusAsync(
        Guid gymId,
        Guid receptionistId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        if (gymId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Gym ID must be provided.");
        }

        if (receptionistId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Receptionist ID must be provided.");
        }

        if (memberId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Member ID must be provided.");
        }

        var member = await _memberRepository.GetByIdAndGymIdForUpdateAsync(memberId, gymId, cancellationToken);
        if (member == null)
        {
            return ApiResponse<MemberDto>.NotFound("Member not found.");
        }

        if (member.Status == MemberStatus.Deleted)
        {
            return ApiResponse<MemberDto>.ValidationFail("Cannot change status of a deleted member.");
        }

        if (member.Status == MemberStatus.Suspended)
        {
            return ApiResponse<MemberDto>.ValidationFail("Suspended member status cannot be toggled directly.");
        }

        member.Status = member.Status == MemberStatus.Active
            ? MemberStatus.Inactive
            : MemberStatus.Active;
        member.UpdatedBy = receptionistId;
        member.UpdatedAt = DateTimeOffset.UtcNow;

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Member {MemberId} ({MemberCode}) status changed to {Status} in Gym {GymId} by User {UserId}",
            member.Id, member.MemberCode, member.Status, gymId, receptionistId);

        return ApiResponse<MemberDto>.Ok(MapToDto(member), $"Member marked as {member.Status}.");
    }

    public async Task<ApiResponse<MemberDto>> DeleteMemberAsync(
        Guid gymId,
        Guid receptionistId,
        Guid memberId,
        CancellationToken cancellationToken = default)
    {
        if (gymId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Gym ID must be provided.");
        }

        if (receptionistId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Receptionist ID must be provided.");
        }

        if (memberId == Guid.Empty)
        {
            return ApiResponse<MemberDto>.ValidationFail("A valid Member ID must be provided.");
        }

        var member = await _memberRepository.GetByIdAndGymIdForUpdateAsync(memberId, gymId, cancellationToken);
        if (member == null)
        {
            return ApiResponse<MemberDto>.NotFound("Member not found.");
        }

        if (member.Status == MemberStatus.Deleted)
        {
            return ApiResponse<MemberDto>.Conflict("Member is already deleted.");
        }

        member.Status = MemberStatus.Deleted;
        member.UpdatedBy = receptionistId;
        member.UpdatedAt = DateTimeOffset.UtcNow;

        await _eventBus.PublishAsync(
            new MemberDeletedV1(
                EventId: Guid.NewGuid(),
                OccurredAtUtc: DateTimeOffset.UtcNow,
                GymId: member.GymId,
                MemberId: member.Id,
                Email: member.Email),
            cancellationToken);

        await _unitOfWork.SaveChangesAsync(cancellationToken);

        _logger.LogInformation(
            "Member {MemberId} ({MemberCode}) soft-deleted (Status={Status}) in Gym {GymId} by User {UserId}",
            member.Id, member.MemberCode, (int)member.Status, gymId, receptionistId);

        return ApiResponse<MemberDto>.Ok(MapToDto(member), "Member deleted successfully.");
    }

    private async Task<string> GenerateUniqueMemberCodeAsync(Guid gymId, CancellationToken cancellationToken)
    {
        var count = await _memberRepository.GetCountByGymIdAsync(gymId, cancellationToken);
        var code = $"MEM-{DateTime.UtcNow:yyMM}-{(count + 1):D4}";

        if (await _memberRepository.ExistsByMemberCodeAsync(gymId, code, cancellationToken))
        {
            code = $"MEM-{DateTime.UtcNow:yyMM}-{Guid.NewGuid().ToString("N")[..6].ToUpperInvariant()}";
        }

        return code;
    }

    private static MemberDto MapToDto(Member m, Membership? explicitMembership = null)
    {
        var current = explicitMembership ?? m.Memberships
            .OrderByDescending(ms => ms.CreatedAt)
            .FirstOrDefault();

        return new MemberDto
        {
            Id = m.Id,
            GymId = m.GymId,
            MemberCode = m.MemberCode,
            FirstName = m.FirstName,
            LastName = m.LastName,
            Email = m.Email,
            PhoneNumber = m.PhoneNumber,
            DateOfBirth = m.DateOfBirth,
            Gender = m.Gender,
            Address = m.Address,
            EmergencyContactName = m.EmergencyContactName,
            EmergencyContactPhone = m.EmergencyContactPhone,
            EmergencyContactRelation = m.EmergencyContactRelation,
            JoiningDate = m.JoiningDate,
            Status = m.Status,
            CurrentMembership = current == null ? null : new MemberCurrentMembershipDto
            {
                MembershipId = current.Id,
                PlanId = current.PlanId,
                PlanName = current.PlanName,
                DurationValue = current.DurationValue,
                DurationUnit = current.DurationUnit,
                Price = current.Price,
                Status = current.Status,
                StartDate = current.StartDate,
                EndDate = current.EndDate
            },
            CreatedBy = m.CreatedBy,
            CreatedAt = m.CreatedAt,
            UpdatedBy = m.UpdatedBy,
            UpdatedAt = m.UpdatedAt
        };
    }
}

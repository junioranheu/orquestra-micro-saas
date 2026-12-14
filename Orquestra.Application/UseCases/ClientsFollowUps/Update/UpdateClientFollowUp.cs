using Microsoft.EntityFrameworkCore;
using Orquestra.Application.UseCases.ClientsFollowUps.Base;
using Orquestra.Application.UseCases.ClientsFollowUps.Shared;
using Orquestra.Application.UseCases.CompanyUsers.CheckIfUserIsLinked;
using Orquestra.Domain.Consts;
using Orquestra.Domain.Entities;
using Orquestra.Infrastructure.Data;
using static Orquestra.Utils.Fixtures.Get;

namespace Orquestra.Application.UseCases.ClientsFollowUps.Update;

public sealed class UpdateClientFollowUp(Context context, ICheckIfUserIsLinkedCompanyUser checkIfUserIsLinkedCompanyUser) : ClientFollowUpBase(context, checkIfUserIsLinkedCompanyUser), IUpdateClientFollowUp
{
    private readonly Context _context = context;

    public async Task Execute(Guid userIdAuth, ClientFollowUpInput input)
    {
        var clientFollowUp = await _context.ClientsFollowUps.
            // AsNoTracking(). // Propositalmente sem AsNoTracking;
            Where(x => x.ClientFollowUpId == input.ClientFollowUpId).
            FirstOrDefaultAsync() ?? throw new KeyNotFoundException(SystemConsts.Warnings.NotFoundData);

        Guid companyId = await Validate(input, userIdAuth, isCreate: false);
        await Update(input, clientFollowUp, companyId);
    }

    #region extras
    private async Task Update(ClientFollowUpInput input, ClientFollowUp clientFollowUp, Guid companyId)
    {
        clientFollowUp.Observation = input.Observation;
        clientFollowUp.ClientFollowUpStatus = input.ClientFollowUpStatus;

        if (input.ImagesFormFile is not null || input.ImagesFormFile?.Count > 0)
        {
            clientFollowUp.Images ??= [];
            clientFollowUp.ImagesContentType ??= [];
            clientFollowUp.Images.Clear();
            clientFollowUp.ImagesContentType.Clear();

            foreach (var item in input.ImagesFormFile)
            {
                using MemoryStream ms = new();
                await item.CopyToAsync(ms);
                byte[] array = ms.ToArray();
                clientFollowUp.Images?.Add(array);
                clientFollowUp.ImagesContentType?.Add(ValidateAndGetImageContentType(item, 3));
            }
        }
        else
        {
            clientFollowUp.Images = [];
            clientFollowUp.ImagesContentType = null;
        }

        clientFollowUp.CompanyId = companyId;
        clientFollowUp.ScheduleId = input.ScheduleId is not null && input.ScheduleId != Guid.Empty ? input.ScheduleId.GetValueOrDefault() : null;

        _context.Update(clientFollowUp);
        await _context.SaveChangesAsync();
    }
    #endregion
}
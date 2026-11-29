using Microsoft.AspNetCore.Identity;
using Microsoft.EntityFrameworkCore;
using TrackUp.Api_.Application.DTOS.Courses;
using TrackUp.Api_.Application.Interfaces;
using TrackUp.Api_.Application.Interfaces.Course;
using TrackUp.Api_.Domain.Model;
using TrackUp.Api_.Domain.Model.Courses;
using TrackUp.Api_.Infrastructure.Data;
using ITFieldDto = TrackUp.Api_.Application.DTOS.Courses.ITFieldDto;
using ITFieldModel = TrackUp.Api_.Domain.Model.Courses.ITField;

namespace TrackUp.Api_.Infrastructure.Courses;

public sealed class TFieldsService(TrackUpDataContext db, UserManager<ApplicationUser> users) : IITFieldService
{
    public async Task<Guid> CreateITFieldAsync(
    ITFieldDto request,
    CancellationToken cancellationToken = default)
    {
        var code = request.Code.Trim().ToUpperInvariant();

        var codeExists = await db.ITFields
            .AnyAsync(
                field => field.Code == code,
                cancellationToken);

        if (codeExists)
        {
            throw new ArgumentException(
                "An IT field with this code already exists.");
        }

        var itField = new ITFieldModel
        {
            Id = Guid.NewGuid(),
            Code = code,
            NameEn = request.NameEn.Trim(),
            NameAr = request.NameAr?.Trim(),
            NameFr = request.NameFr?.Trim(),
            IsActive = true
        };

        db.ITFields.Add(itField);

        await db.SaveChangesAsync(cancellationToken);

        return itField.Id;
    }
    public async Task<IReadOnlyList<ITFieldDto>> GetITFieldsAsync(CancellationToken cancellationToken = default) =>
    await db.ITFields.AsNoTracking().Where(f => f.IsActive).OrderBy(f => f.NameEn)
        .Select(f => new ITFieldDto { Id = f.Id, Code = f.Code, NameEn = f.NameEn, NameAr = f.NameAr, NameFr = f.NameFr })
        .ToListAsync(cancellationToken);
}

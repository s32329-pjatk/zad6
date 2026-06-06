using Microsoft.EntityFrameworkCore;
using WebApplication1.Data;
using WebApplication1.DTOs;
using WebApplication1.Models;

namespace WebApplication1.Services;

public class PatientsService(Zad6Context dbContext)
{
    public async Task<IReadOnlyCollection<PatientResponse>> GetPatientsAsync(string? searchTerm)
    {
        var patientsQuery = dbContext.Patients
            .AsNoTracking()
            .AsSplitQuery()
            .Include(patient => patient.Admissions)
                .ThenInclude(admission => admission.Ward)
            .Include(patient => patient.BedAssignments)
                .ThenInclude(assignment => assignment.Bed)
                    .ThenInclude(bed => bed.BedType)
            .Include(patient => patient.BedAssignments)
                .ThenInclude(assignment => assignment.Bed)
                    .ThenInclude(bed => bed.Room)
                        .ThenInclude(room => room.Ward)
            .AsQueryable();

        if (!string.IsNullOrWhiteSpace(searchTerm))
        {
            var searchPattern = $"%{searchTerm.Trim().ToLower()}%";

            patientsQuery = patientsQuery.Where(patient =>
                EF.Functions.Like(patient.FirstName.ToLower(), searchPattern) ||
                EF.Functions.Like(patient.LastName.ToLower(), searchPattern));
        }

        var patients = await patientsQuery.ToListAsync();
        return patients.Select(MapPatient).ToList();
    }

    public async Task<BedAssignmentResponse> AssignBedAsync(string pesel, CreateBedAssignmentRequest request)
    {
        ValidateAssignmentRequest(request);

        if (!await dbContext.Patients.AnyAsync(patient => patient.Pesel == pesel))
        {
            throw new KeyNotFoundException($"Patient with PESEL '{pesel}' was not found.");
        }

        var wardName = request.Ward.Trim();
        var bedTypeName = request.BedType.Trim();

        var ward = await dbContext.Wards
            .AsNoTracking()
            .FirstOrDefaultAsync(currentWard => currentWard.Name == wardName);

        if (ward is null)
        {
            throw new KeyNotFoundException($"Ward '{wardName}' was not found.");
        }

        var bedType = await dbContext.BedTypes
            .AsNoTracking()
            .FirstOrDefaultAsync(currentBedType => currentBedType.Name == bedTypeName);

        if (bedType is null)
        {
            throw new KeyNotFoundException($"Bed type '{bedTypeName}' was not found.");
        }

        var availableBed = await dbContext.Beds
            .Include(bed => bed.BedType)
            .Include(bed => bed.Room)
                .ThenInclude(room => room.Ward)
            .Where(bed => bed.BedTypeId == bedType.Id && bed.Room.WardId == ward.Id)
            .Where(bed => !bed.BedAssignments.Any(assignment =>
                (request.To == null || assignment.From < request.To.Value) &&
                (assignment.To == null || request.From < assignment.To.Value)))
            .OrderBy(bed => bed.Id)
            .FirstOrDefaultAsync();

        if (availableBed is null)
        {
            throw new KeyNotFoundException(
                $"No available bed of type '{bedTypeName}' was found in ward '{wardName}' for the requested period.");
        }

        var bedAssignment = new BedAssignment
        {
            PatientPesel = pesel,
            BedId = availableBed.Id,
            From = request.From,
            To = request.To
        };

        dbContext.BedAssignments.Add(bedAssignment);
        await dbContext.SaveChangesAsync();

        return new BedAssignmentResponse(
            bedAssignment.Id,
            bedAssignment.From,
            bedAssignment.To,
            MapBed(availableBed));
    }

    private static void ValidateAssignmentRequest(CreateBedAssignmentRequest request)
    {
        if (request.From == default)
        {
            throw new ArgumentException("The 'from' field is required.");
        }

        if (string.IsNullOrWhiteSpace(request.Ward))
        {
            throw new ArgumentException("The 'ward' field is required.");
        }

        if (string.IsNullOrWhiteSpace(request.BedType))
        {
            throw new ArgumentException("The 'bedType' field is required.");
        }

        if (request.To.HasValue && request.To.Value <= request.From)
        {
            throw new ArgumentException("The 'to' field must be greater than 'from' when provided.");
        }
    }

    private static PatientResponse MapPatient(Patient patient)
    {
        return new PatientResponse(
            patient.Pesel,
            patient.FirstName,
            patient.LastName,
            patient.Age,
            patient.Sex ? "Male" : "Female",
            patient.Admissions
                .OrderBy(admission => admission.AdmissionDate)
                .Select(MapAdmission)
                .ToList(),
            patient.BedAssignments
                .OrderBy(assignment => assignment.From)
                .Select(MapBedAssignment)
                .ToList());
    }

    private static AdmissionResponse MapAdmission(Admission admission)
    {
        return new AdmissionResponse(
            admission.Id,
            admission.AdmissionDate,
            admission.DischargeDate,
            MapWard(admission.Ward));
    }

    private static BedAssignmentResponse MapBedAssignment(BedAssignment assignment)
    {
        return new BedAssignmentResponse(
            assignment.Id,
            assignment.From,
            assignment.To,
            MapBed(assignment.Bed));
    }

    private static BedResponse MapBed(Bed bed)
    {
        return new BedResponse(
            bed.Id,
            new BedTypeResponse(
                bed.BedType.Id,
                bed.BedType.Name,
                bed.BedType.Description),
            new RoomResponse(
                bed.Room.Id,
                bed.Room.HasTv,
                MapWard(bed.Room.Ward)));
    }

    private static WardResponse MapWard(Ward ward)
    {
        return new WardResponse(ward.Id, ward.Name, ward.Description);
    }
}

namespace WebApplication1.DTOs;

public record PatientResponse(
    string Pesel,
    string FirstName,
    string LastName,
    int Age,
    string Sex,
    IReadOnlyCollection<AdmissionResponse> Admissions,
    IReadOnlyCollection<BedAssignmentResponse> BedAssignments);

public record AdmissionResponse(
    int Id,
    DateTime AdmissionDate,
    DateTime? DischargeDate,
    WardResponse Ward);

public record WardResponse(
    int Id,
    string Name,
    string Description);

public record BedAssignmentResponse(
    int Id,
    DateTime From,
    DateTime? To,
    BedResponse Bed);

public record BedResponse(
    int Id,
    BedTypeResponse BedType,
    RoomResponse Room);

public record BedTypeResponse(
    int Id,
    string Name,
    string Description);

public record RoomResponse(
    string Id,
    bool HasTv,
    WardResponse Ward);

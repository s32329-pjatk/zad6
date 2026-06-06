using Microsoft.AspNetCore.Mvc;
using WebApplication1.DTOs;
using WebApplication1.Services;

namespace WebApplication1.Controllers;

[ApiController]
[Route("api/patients")]
public class PatientsController(PatientsService patientsService) : ControllerBase
{
    [HttpGet]
    [ProducesResponseType(typeof(IReadOnlyCollection<PatientResponse>), StatusCodes.Status200OK)]
    public async Task<ActionResult<IReadOnlyCollection<PatientResponse>>> GetPatients([FromQuery] string? search)
    {
        var patients = await patientsService.GetPatientsAsync(search);
        return Ok(patients);
    }

    [HttpPost("{pesel}/bedassignments")]
    [ProducesResponseType(typeof(BedAssignmentResponse), StatusCodes.Status201Created)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status400BadRequest)]
    [ProducesResponseType(typeof(ErrorResponse), StatusCodes.Status404NotFound)]
    public async Task<ActionResult<BedAssignmentResponse>> AssignBed(
        string pesel,
        [FromBody] CreateBedAssignmentRequest request)
    {
        try
        {
            var assignment = await patientsService.AssignBedAsync(pesel, request);
            return Created($"/api/patients/{pesel}/bedassignments/{assignment.Id}", assignment);
        }
        catch (ArgumentException exception)
        {
            return BadRequest(new ErrorResponse(exception.Message));
        }
        catch (KeyNotFoundException exception)
        {
            return NotFound(new ErrorResponse(exception.Message));
        }
    }
}

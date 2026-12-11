using System.ComponentModel.DataAnnotations;
using Microsoft.AspNetCore.Mvc;
using SafetyPlatform.Filters;
using SafetyPlatform.Models;
using SafetyPlatform.Services;

namespace SafetyPlatform.Controllers.Api;

public class IncidentDto
{
    public int Id { get; set; }
    [Required, StringLength(150)] public string Title { get; set; } = "";
    [Required, StringLength(2000)] public string Description { get; set; } = "";
    public DateTime IncidentDate { get; set; } = DateTime.Now;
    [Required, StringLength(150)] public string Location { get; set; } = "";
    public IncidentSeverity Severity { get; set; }
    public IncidentStatus Status { get; set; } = IncidentStatus.Reported;
    [Range(1, int.MaxValue)] public int DepartmentId { get; set; }
    public int? WorkerId { get; set; }
    public string? DepartmentName { get; set; }

    public static IncidentDto From(Incident i) => new()
    {
        Id = i.Id, Title = i.Title, Description = i.Description, IncidentDate = i.IncidentDate,
        Location = i.Location, Severity = i.Severity, Status = i.Status,
        DepartmentId = i.DepartmentId, WorkerId = i.WorkerId, DepartmentName = i.Department?.Name
    };
}

/// <summary>RESTful Web API. GET is open; POST/PUT/DELETE need the X-Api-Key header. Uses attribute routing.</summary>
[ApiController]
[Route("api/incidents")]
public class IncidentsApiController : ControllerBase
{
    private readonly IIncidentService _service;
    public IncidentsApiController(IIncidentService service) => _service = service;

    // GET api/incidents?search=fire&severity=Critical&status=Closed
    [HttpGet]
    public async Task<ActionResult<IEnumerable<IncidentDto>>> GetAll(string? search, IncidentSeverity? severity, IncidentStatus? status)
    {
        var list = await _service.GetFilteredAsync(search, severity, status);
        return Ok(list.Select(IncidentDto.From));
    }

    // GET api/incidents/5
    [HttpGet("{id:int}")]
    public async Task<ActionResult<IncidentDto>> Get(int id)
    {
        var incident = await _service.GetAsync(id);
        return incident == null ? NotFound(new { error = $"Incident {id} not found." }) : Ok(IncidentDto.From(incident));
    }

    // GET api/incidents/severity/Critical
    [HttpGet("severity/{severity}")]
    public async Task<ActionResult<IEnumerable<IncidentDto>>> BySeverity(IncidentSeverity severity)
    {
        var list = await _service.GetFilteredAsync(null, severity, null);
        return Ok(list.Select(IncidentDto.From));
    }

    // POST api/incidents
    [HttpPost, ApiKey]
    public async Task<ActionResult<IncidentDto>> Create(IncidentDto dto)
    {
        var incident = new Incident
        {
            Title = dto.Title, Description = dto.Description, IncidentDate = dto.IncidentDate,
            Location = dto.Location, Severity = dto.Severity, Status = IncidentStatus.Reported,
            DepartmentId = dto.DepartmentId, WorkerId = dto.WorkerId
        };
        var created = await _service.CreateAsync(incident);
        dto.Id = created.Id;
        dto.Status = created.Status;
        return CreatedAtAction(nameof(Get), new { id = created.Id }, dto);
    }

    // PUT api/incidents/5
    [HttpPut("{id:int}"), ApiKey]
    public async Task<IActionResult> Update(int id, IncidentDto dto)
    {
        if (id != dto.Id) return BadRequest(new { error = "Id in URL and body do not match." });

        var ok = await _service.UpdateAsync(new Incident
        {
            Id = dto.Id, Title = dto.Title, Description = dto.Description, IncidentDate = dto.IncidentDate,
            Location = dto.Location, Severity = dto.Severity, Status = dto.Status,
            DepartmentId = dto.DepartmentId, WorkerId = dto.WorkerId
        });
        return ok ? NoContent() : NotFound(new { error = $"Incident {id} not found." });
    }

    // DELETE api/incidents/5
    [HttpDelete("{id:int}"), ApiKey]
    public async Task<IActionResult> Delete(int id) =>
        await _service.DeleteAsync(id) ? NoContent() : NotFound(new { error = $"Incident {id} not found." });
}

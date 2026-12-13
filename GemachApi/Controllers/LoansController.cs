using GemachApi.Dtos;
using GemachApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GemachApi.Controllers;

[ApiController]
[Route("api/loans")]
public class LoansController : ControllerBase
{
    private readonly ILoanService _loanService;

    public LoansController(ILoanService loanService)
    {
        _loanService = loanService;
    }

    // GET /api/loans/active
    [HttpGet("active")]
    public ActionResult<List<LoanDto>> GetActive()
    {
        return Ok(_loanService.GetActive());
    }

    // POST /api/loans
    [HttpPost]
    public IActionResult Create(CreateLoanRequest request)
    {
        var result = _loanService.Create(request);
        return result.Status switch
        {
            ServiceStatus.Ok => StatusCode(StatusCodes.Status201Created, result.Data),
            ServiceStatus.Conflict => Conflict(new { error = result.Error }),
            ServiceStatus.NotFound => NotFound(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error })
        };
    }

    // POST /api/loans/{id}/return
    [HttpPost("{id:int}/return")]
    public IActionResult Return(int id)
    {
        var result = _loanService.Return(id);
        return result.Status switch
        {
            ServiceStatus.Ok => Ok(result.Data),
            ServiceStatus.NotFound => NotFound(new { error = result.Error }),
            ServiceStatus.Conflict => Conflict(new { error = result.Error }),
            _ => BadRequest(new { error = result.Error })
        };
    }
}

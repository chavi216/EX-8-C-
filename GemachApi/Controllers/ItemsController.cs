using GemachApi.Dtos;
using GemachApi.Services;
using Microsoft.AspNetCore.Mvc;

namespace GemachApi.Controllers;

[ApiController]
[Route("api/items")]
public class ItemsController : ControllerBase
{
    // ה-Controller לא מכיר את GemachContext - רק את השירות
    private readonly IItemService _itemService;

    public ItemsController(IItemService itemService)
    {
        _itemService = itemService;
    }

    // GET /api/items
    [HttpGet]
    public ActionResult<List<ItemDto>> GetAll()
    {
        return Ok(_itemService.GetAll());
    }

    // GET /api/items/{id}
    [HttpGet("{id:int}")]
    public ActionResult<ItemDetailsDto> GetById(int id)
    {
        var item = _itemService.GetById(id);
        return item == null ? NotFound(new { error = $"פריט {id} לא נמצא." }) : Ok(item);
    }

    // PUT /api/items/{id}
    [HttpPut("{id:int}")]
    public IActionResult Update(int id, UpdateItemDto dto)
    {
        var result = _itemService.Update(id, dto);
        return result.Status switch
        {
            ServiceStatus.Ok => Ok(result.Data),
            ServiceStatus.NotFound => NotFound(new { error = result.Error }),
            ServiceStatus.Conflict => Conflict(new { error = result.Error, current = result.Data }),
            _ => BadRequest(new { error = result.Error })
        };
    }
}

using Microsoft.AspNetCore.Mvc;
using FromHomeToHome.Core.DTOs;
using FromHomeToHome.Backend.Services;

namespace FromHomeToHome.Backend.Controllers;

[Route("api/[controller]")]
[ApiController]
public class GameController : ControllerBase
{
    private readonly IGameService _gameService;
    private readonly ILogger<GameController> _logger;

    public GameController(IGameService gameService, ILogger<GameController> logger)
    {
        _gameService = gameService;
        _logger = logger;
    }

    // קבלת ניחוש מהשחקן וחישוב המרחק והניקוד בשרת
    [HttpPost("guess")]
    public async Task<IActionResult> SubmitGuess([FromBody] SubmitGuessDto guessDto)
    {
        if (guessDto == null)
        {
            return BadRequest("נתוני הניחוש לא תקינים.");
        }

        if (guessDto.UserId <= 0 || guessDto.LocationId <= 0)
        {
            return BadRequest("מזהה משתמש או מיקום לא תקין.");
        }

        if (!IsValidCoordinates(guessDto.GuessedLat, guessDto.GuessedLng))
        {
            return BadRequest("הקואורדינטות שהוזנו לא תקינות.");
        }

        try
        {
            var result = await _gameService.SubmitGuessAsync(guessDto);
            return Ok(result);
        }
        catch (KeyNotFoundException ex)
        {
            _logger.LogWarning(ex, "SubmitGuess failed: UserId={UserId}, LocationId={LocationId}",
                guessDto.UserId, guessDto.LocationId);
            return NotFound(ex.Message);
        }
        catch (Exception ex)
        {
            _logger.LogError(ex, "Unhandled error in SubmitGuess for UserId={UserId}, LocationId={LocationId}",
                guessDto.UserId, guessDto.LocationId);
            return StatusCode(StatusCodes.Status500InternalServerError, "אירעה שגיאה פנימית בשרת. נא לנסות שוב מאוחר יותר.");
        }
    }

    // בדיקה שהקואורדינטות הן מספרים תקינים בטווח הגאוגרפי המותר
    private static bool IsValidCoordinates(double latitude, double longitude)
    {
        if (double.IsNaN(latitude) || double.IsInfinity(latitude) ||
            double.IsNaN(longitude) || double.IsInfinity(longitude))
        {
            return false;
        }

        return latitude is >= -90 and <= 90 && longitude is >= -180 and <= 180;
    }
}
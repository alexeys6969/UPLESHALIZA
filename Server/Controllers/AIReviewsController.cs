using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.AIReviews;
using Server.Models;

namespace Server.Controllers
{
    public class AIReviewsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public AIReviewsController(ApplicationDbContext context)
        {
            _context = context;
        }

        // GET: api/ai-reviews
        [HttpGet]
        public async Task<IActionResult> GetAll()
        {
            var reviews = await _context.AIReviews
                .AsNoTracking()
                .ToListAsync();

            return Ok(reviews);
        }

        // GET: api/ai-reviews/5
        [HttpGet("{id}")]
        public async Task<IActionResult> GetById(int id)
        {
            var review = await _context.AIReviews
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ReviewId == id);

            if (review == null)
                return NotFound(new { message = "Проверка не найдена" });

            return Ok(review);
        }

        // GET: api/ai-reviews/submission/5
        [HttpGet("submission/{submissionId}")]
        public async Task<IActionResult> GetBySubmission(int submissionId)
        {
            var reviews = await _context.AIReviews
                .AsNoTracking()
                .Where(x => x.SubmissionId == submissionId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return Ok(reviews);
        }

        // POST: api/ai-reviews
        [HttpPost]
        public async Task<IActionResult> Create(
            CreateAIReviewDto dto)
        {
            var submissionExists = await _context.CourseworkSubmissions
                .AnyAsync(x => x.SubmissionId == dto.SubmissionId);

            if (!submissionExists)
                return BadRequest(new { message = "Работа не найдена" });

            var review = new AIReview
            {
                SubmissionId = dto.SubmissionId,
                AIScore = dto.AIScore,
                FeedbackText = dto.FeedbackText,
                AIModelUsed = dto.AIModelUsed,
                CreatedAt = DateTime.UtcNow
            };

            _context.AIReviews.Add(review);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = review.ReviewId },
                review
            );
        }

        // DELETE: api/ai-reviews/5
        [HttpDelete("{id}")]
        public async Task<IActionResult> Delete(int id)
        {
            var review = await _context.AIReviews.FindAsync(id);

            if (review == null)
                return NotFound(new { message = "Проверка не найдена" });

            _context.AIReviews.Remove(review);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}

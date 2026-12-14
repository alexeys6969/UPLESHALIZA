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

        /// <summary>
        /// Получает список всех проверок курсовых работ,
        /// выполненных искусственным интеллектом.
        /// </summary>
        /// <remarks>
        /// Выполняет запрос к таблице AIReviews.
        /// Результаты возвращаются без отслеживания изменений
        /// Entity Framework, поскольку операция предназначена
        /// только для чтения данных.
        /// </remarks>
        /// <returns>
        /// Список всех проверок при успешном выполнении запроса.
        /// </returns>
        /// <response code="200">
        /// Список проверок успешно получен.
        /// Если записей нет, возвращается пустой список.
        /// </response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<AIReview>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var reviews = await _context.AIReviews
                .AsNoTracking()
                .ToListAsync();

            return Ok(reviews);
        }

        /// <summary>
        /// Получает результат проверки по его идентификатору.
        /// </summary>
        /// <param name="id">
        /// Уникальный идентификатор результата проверки.
        /// </param>
        /// <returns>
        /// Найденный результат проверки.
        /// </returns>
        /// <response code="200">
        /// Проверка успешно найдена и возвращена.
        /// </response>
        /// <response code="404">
        /// Проверка с указанным идентификатором не найдена.
        /// </response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(AIReview), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var review = await _context.AIReviews
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.ReviewId == id);

            if (review == null)
                return NotFound(new { message = "Проверка не найдена" });

            return Ok(review);
        }

        /// <summary>
        /// Получает историю проверок определённой курсовой работы.
        /// </summary>
        /// <remarks>
        /// Позволяет просмотреть все результаты проверки,
        /// относящиеся к одной отправленной курсовой работе.
        /// Результаты сортируются по дате создания:
        /// от самой новой проверки к самой старой.
        /// </remarks>
        /// <param name="submissionId">
        /// Уникальный идентификатор отправленной курсовой работы.
        /// </param>
        /// <returns>
        /// Список результатов проверки указанной работы.
        /// </returns>
        /// <response code="200">
        /// Список проверок успешно получен.
        /// Если проверок нет, возвращается пустой список.
        /// </response>
        [HttpGet("submission/{submissionId}")]
        [ProducesResponseType(typeof(IEnumerable<AIReview>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetBySubmission(int submissionId)
        {
            var reviews = await _context.AIReviews
                .AsNoTracking()
                .Where(x => x.SubmissionId == submissionId)
                .OrderByDescending(x => x.CreatedAt)
                .ToListAsync();

            return Ok(reviews);
        }

        /// <summary>
        /// Создаёт новую запись о проверке курсовой работы
        /// искусственным интеллектом.
        /// </summary>
        /// <remarks>
        /// Перед созданием записи проверяется существование
        /// курсовой работы с указанным идентификатором.
        ///
        /// Если работа существует, создаётся новая запись,
        /// содержащая оценку ИИ, текст отзыва, название модели
        /// искусственного интеллекта и дату создания проверки.
        ///
        /// После сохранения возвращается HTTP 201 Created
        /// и ссылка на созданный результат проверки.
        /// </remarks>
        /// <param name="dto">
        /// Объект передачи данных, содержащий:
        /// идентификатор курсовой работы, оценку ИИ,
        /// текст отзыва и название модели ИИ.
        /// </param>
        /// <returns>
        /// Созданная запись о проверке.
        /// </returns>
        /// <response code="201">
        /// Результат проверки успешно создан.
        /// </response>
        /// <response code="400">
        /// Курсовая работа с указанным идентификатором не найдена.
        /// </response>
        [HttpPost]
        [ProducesResponseType(typeof(AIReview), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create(CreateAIReviewDto dto)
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

        /// <summary>
        /// Удаляет результат проверки по его идентификатору.
        /// </summary>
        /// <remarks>
        /// Выполняет поиск результата проверки в базе данных.
        /// Если запись найдена, она удаляется.
        /// Изменения сохраняются в базе данных.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор результата проверки,
        /// который необходимо удалить.
        /// </param>
        /// <returns>
        /// Результат выполнения операции удаления.
        /// </returns>
        /// <response code="204">
        /// Результат проверки успешно удалён.
        /// Ответ не содержит тела.
        /// </response>
        /// <response code="404">
        /// Проверка с указанным идентификатором не найдена.
        /// </response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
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

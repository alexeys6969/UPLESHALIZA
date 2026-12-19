using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.Submissions;
using Server.Models;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/coursework-submissions")]
    public class CourseworkSubmissionsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;

        public CourseworkSubmissionsController(
            ApplicationDbContext context)
        {
            _context = context;
        }

        /// <summary>
        /// Получает список всех отправленных курсовых работ.
        /// </summary>
        /// <remarks>
        /// Выполняет запрос к таблице CourseworkSubmissions.
        /// Данные возвращаются без отслеживания изменений Entity Framework,
        /// поскольку операция предназначена только для чтения.
        /// </remarks>
        /// <returns>
        /// Список всех отправленных курсовых работ.
        /// </returns>
        /// <response code="200">
        /// Список работ успешно получен.
        /// Если записи отсутствуют, возвращается пустой список.
        /// </response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CourseworkSubmission>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .ToListAsync();

            return Ok(submissions);
        }

        /// <summary>
        /// Получает информацию о курсовой работе по её идентификатору.
        /// </summary>
        /// <remarks>
        /// Выполняет поиск работы по уникальному идентификатору.
        /// Дополнительно загружает связанные с работой результаты
        /// проверок искусственного интеллекта.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор отправленной курсовой работы.
        /// </param>
        /// <returns>
        /// Информация о найденной работе, включая историю проверок ИИ.
        /// </returns>
        /// <response code="200">
        /// Работа успешно найдена и возвращена.
        /// </response>
        /// <response code="404">
        /// Работа с указанным идентификатором не найдена.
        /// </response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(CourseworkSubmission), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var submission = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Include(x => x.AIReviews)
                .FirstOrDefaultAsync(x => x.SubmissionId == id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            return Ok(submission);
        }

        /// <summary>
        /// Получает список курсовых работ определённого студента.
        /// </summary>
        /// <param name="studentId">
        /// Уникальный идентификатор студента.
        /// </param>
        /// <returns>
        /// Список курсовых работ, принадлежащих указанному студенту.
        /// </returns>
        /// <response code="200">
        /// Список работ успешно получен.
        /// Если у студента нет работ, возвращается пустой список.
        /// </response>
        [HttpGet("student/{studentId}")]
        [ProducesResponseType(typeof(IEnumerable<CourseworkSubmission>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByStudent(int studentId)
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.StudentId == studentId)
                .ToListAsync();

            return Ok(submissions);
        }

        /// <summary>
        /// Получает список курсовых работ, отправленных на определённое задание.
        /// </summary>
        /// <param name="assignmentId">
        /// Уникальный идентификатор задания, по которому необходимо
        /// получить список отправленных работ.
        /// </param>
        /// <returns>
        /// Список работ, связанных с указанным заданием.
        /// </returns>
        /// <response code="200">
        /// Список работ успешно получен.
        /// Если отправленные работы отсутствуют, возвращается пустой список.
        /// </response>
        [HttpGet("assignment/{assignmentId}")]
        [ProducesResponseType(typeof(IEnumerable<CourseworkSubmission>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByAssignment(int assignmentId)
        {
            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.AssignmentId == assignmentId)
                .ToListAsync();

            return Ok(submissions);
        }

        /// <summary>
        /// Создаёт новую запись об отправленной курсовой работе.
        /// </summary>
        /// <remarks>
        /// Перед созданием записи проверяется существование задания,
        /// к которому будет привязана курсовая работа.
        ///
        /// При создании сохраняются идентификаторы задания и студента,
        /// а также путь к файлу курсовой работы.
        ///
        /// Если путь к файлу указан, работа получает статус Submitted,
        /// а дата отправки устанавливается автоматически.
        ///
        /// Если файл не указан, работа получает статус NotSubmitted,
        /// а дата отправки остаётся пустой.
        ///
        /// Для новой записи устанавливается номер версии 1
        /// и автоматически задаётся дата создания.
        /// </remarks>
        /// <param name="dto">
        /// Объект передачи данных, содержащий идентификатор задания,
        /// идентификатор студента и путь к файлу курсовой работы.
        /// </param>
        /// <returns>
        /// Созданная запись о курсовой работе.
        /// </returns>
        /// <response code="201">
        /// Запись успешно создана.
        /// </response>
        /// <response code="400">
        /// Задание с указанным идентификатором не найдено
        /// или переданы некорректные данные.
        /// </response>
        [HttpPost]
        [ProducesResponseType(typeof(CourseworkSubmission), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create([FromForm] CreateSubmissionDto dto)
        {
            var assignmentExists = await _context.CourseworkAssignments
                .AnyAsync(x => x.AssignmentId == dto.AssignmentId);
            if (!assignmentExists)
                return BadRequest(new { message = "Задание не найдено" });

            string? savedFilePath = null;

            // Если файл передан, сохраняем его
            if (dto.File != null && dto.File.Length > 0)
            {
                // Проверяем расширение
                var allowedExtensions = new[] { ".pdf", ".docx" };
                var extension = Path.GetExtension(dto.File.FileName).ToLowerInvariant();

                if (!allowedExtensions.Contains(extension))
                {
                    return BadRequest(new { message = "Допустимы только PDF и DOCX файлы" });
                }

                // Проверяем размер (20 МБ)
                if (dto.File.Length > 20 * 1024 * 1024)
                {
                    return BadRequest(new { message = "Файл слишком большой (максимум 20 МБ)" });
                }

                // Создаём папку для загрузок, если её нет
                var uploadsFolder = Path.Combine(Directory.GetCurrentDirectory(), "wwwroot", "uploads");
                if (!Directory.Exists(uploadsFolder))
                {
                    Directory.CreateDirectory(uploadsFolder);
                }

                // Генерируем уникальное имя файла
                var fileName = $"{Guid.NewGuid()}{extension}";
                var filePath = Path.Combine(uploadsFolder, fileName);

                // Сохраняем файл
                using (var stream = new FileStream(filePath, FileMode.Create))
                {
                    await dto.File.CopyToAsync(stream);
                }

                // Сохраняем путь для БД (относительный путь)
                savedFilePath = $"/uploads/{fileName}";
            }
            else if (dto.FilePath != null)
            {
                // Если файл не передан, но указан путь (для обратной совместимости)
                savedFilePath = dto.FilePath;
            }

            var submission = new CourseworkSubmission
            {
                AssignmentId = dto.AssignmentId,
                StudentId = dto.StudentId,
                FilePath = savedFilePath,
                SubmittedAt = savedFilePath != null ? DateTime.UtcNow : null,
                Status = savedFilePath == null ? "NotSubmitted" : "Submitted",
                VersionNumber = 1,
                CreatedAt = DateTime.UtcNow
            };

            _context.CourseworkSubmissions.Add(submission);
            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = submission.SubmissionId },
                submission
            );
        }

        /// <summary>
        /// Обновляет информацию об отправленной курсовой работе.
        /// </summary>
        /// <remarks>
        /// Выполняет поиск работы по идентификатору.
        /// Если запись найдена, обновляет её статус, путь к файлу
        /// и комментарий преподавателя.
        ///
        /// После изменения данные сохраняются в базе данных.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор курсовой работы,
        /// информацию о которой необходимо изменить.
        /// </param>
        /// <param name="dto">
        /// Объект передачи данных, содержащий новый статус,
        /// путь к файлу и комментарий преподавателя.
        /// </param>
        /// <returns>
        /// Обновлённая запись курсовой работы.
        /// </returns>
        /// <response code="200">
        /// Информация о работе успешно обновлена.
        /// </response>
        /// <response code="404">
        /// Работа с указанным идентификатором не найдена.
        /// </response>
        /// <response code="400">
        /// Переданы некорректные данные запроса.
        /// </response>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(CourseworkSubmission), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(
            int id,
            UpdateSubmissionDto dto)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            submission.Status = dto.Status;
            submission.FilePath = dto.FilePath;
            submission.TeacherComment = dto.TeacherComment;

            await _context.SaveChangesAsync();

            return Ok(submission);
        }

        /// <summary>
        /// Устанавливает или изменяет итоговую оценку за курсовую работу.
        /// </summary>
        /// <remarks>
        /// Выполняет поиск работы по идентификатору.
        /// Если работа найдена, устанавливает переданную оценку
        /// и автоматически изменяет её статус на Graded.
        ///
        /// После сохранения возвращает сообщение об успешной операции,
        /// итоговую оценку и текущий статус работы.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор курсовой работы,
        /// за которую необходимо выставить оценку.
        /// </param>
        /// <param name="dto">
        /// Объект передачи данных, содержащий итоговую оценку.
        /// </param>
        /// <returns>
        /// Сообщение о результате операции, оценка и статус работы.
        /// </returns>
        /// <response code="200">
        /// Оценка успешно установлена.
        /// </response>
        /// <response code="404">
        /// Работа с указанным идентификатором не найдена.
        /// </response>
        /// <response code="400">
        /// Передана некорректная оценка.
        /// </response>
        [HttpPatch("{id}/grade")]
        [ProducesResponseType(StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> UpdateGrade(
            int id,
            UpdateGradeDto dto)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            submission.Grade = dto.Grade;
            submission.Status = "Graded";

            await _context.SaveChangesAsync();

            return Ok(new
            {
                message = "Оценка успешно выставлена",
                submission.Grade,
                submission.Status
            });
        }

        /// <summary>
        /// Изменяет статус отправленной курсовой работы.
        /// </summary>
        /// <remarks>
        /// Позволяет изменить этап обработки курсовой работы.
        ///
        /// Допустимые значения статуса:
        /// - NotSubmitted — работа ещё не отправлена;
        /// - Submitted — работа отправлена студентом;
        /// - AIReview — работа находится на проверке искусственным интеллектом;
        /// - TeacherReview — работа ожидает проверки преподавателем;
        /// - RevisionRequired — требуется доработка работы;
        /// - Graded — работа проверена и оценена.
        ///
        /// Перед сохранением проверяется, входит ли переданное значение
        /// в список допустимых статусов.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор курсовой работы,
        /// статус которой необходимо изменить.
        /// </param>
        /// <param name="status">
        /// Новое значение статуса курсовой работы.
        /// </param>
        /// <returns>
        /// Обновлённая запись курсовой работы.
        /// </returns>
        /// <response code="200">
        /// Статус успешно изменён.
        /// </response>
        /// <response code="400">
        /// Передан недопустимый статус.
        /// </response>
        /// <response code="404">
        /// Работа с указанным идентификатором не найдена.
        /// </response>
        [HttpPatch("{id}/status")]
        [ProducesResponseType(typeof(CourseworkSubmission), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> UpdateStatus(
            int id,
            [FromBody] string status)
        {
            var submission = await _context.CourseworkSubmissions
                .FindAsync(id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            var allowedStatuses = new[]
            {
                "NotSubmitted",
                "Submitted",
                "AIReview",
                "TeacherReview",
                "RevisionRequired",
                "Graded"
            };

            if (!allowedStatuses.Contains(status))
            {
                return BadRequest(new
                {
                    message = "Недопустимый статус"
                });
            }

            submission.Status = status;

            await _context.SaveChangesAsync();

            return Ok(submission);
        }

        /// <summary>
        /// Удаляет запись об отправленной курсовой работе.
        /// </summary>
        /// <remarks>
        /// Перед удалением проверяется существование работы
        /// и наличие связанных результатов проверок искусственного интеллекта.
        ///
        /// Если у работы имеются связанные проверки ИИ,
        /// удаление запрещается. Сначала необходимо удалить
        /// все связанные записи AIReviews.
        ///
        /// Если связанных проверок нет, запись удаляется из базы данных.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор курсовой работы,
        /// которую необходимо удалить.
        /// </param>
        /// <returns>
        /// Результат выполнения операции удаления.
        /// </returns>
        /// <response code="204">
        /// Работа успешно удалена.
        /// Ответ не содержит тела.
        /// </response>
        /// <response code="404">
        /// Работа с указанным идентификатором не найдена.
        /// </response>
        /// <response code="409">
        /// У работы имеются связанные проверки ИИ.
        /// Перед удалением работы необходимо удалить эти проверки.
        /// </response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            var submission = await _context.CourseworkSubmissions
                .Include(x => x.AIReviews)
                .FirstOrDefaultAsync(x => x.SubmissionId == id);

            if (submission == null)
                return NotFound(new { message = "Работа не найдена" });

            if (submission.AIReviews.Any())
            {
                return Conflict(new
                {
                    message = "Сначала необходимо удалить связанные проверки ИИ"
                });
            }

            _context.CourseworkSubmissions.Remove(submission);

            await _context.SaveChangesAsync();

            return NoContent();
        }
    }
}

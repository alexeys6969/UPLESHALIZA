using Microsoft.AspNetCore.Authorization;
using Microsoft.AspNetCore.Http.HttpResults;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;
using Server.Context;
using Server.DTO.Assignments;
using Server.Models;
using System.Diagnostics.CodeAnalysis;

namespace Server.Controllers
{
    [ApiController]
    [Route("api/coursework-assignments")]
    public class CourseworkAssignmentsController : ControllerBase
    {
        private readonly ApplicationDbContext _context;
        public CourseworkAssignmentsController(ApplicationDbContext context)
        {
            _context = context;
        }
        /// <summary>
        /// Получает список всех заданий на выполнение курсовых работ.
        /// </summary>
        /// <remarks>
        /// Выполняет запрос к таблице CourseworkAssignments.
        /// Данные возвращаются без отслеживания изменений Entity Framework,
        /// поскольку операция предназначена только для чтения.
        /// </remarks>
        /// <returns>
        /// Список всех заданий.
        /// </returns>
        /// <response code="200">
        /// Список заданий успешно получен.
        /// Если заданий нет, возвращается пустой список.
        /// </response>
        [HttpGet]
        [ProducesResponseType(typeof(IEnumerable<CourseworkAssignment>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetAll()
        {
            var assignments = await _context.CourseworkAssignments
                .AsNoTracking()
                .ToListAsync();

            return Ok(assignments);
        }

        /// <summary>
        /// Получает задание по его уникальному идентификатору.
        /// </summary>
        /// <param name="id">
        /// Уникальный идентификатор задания.
        /// </param>
        /// <returns>
        /// Информация о найденном задании.
        /// </returns>
        /// <response code="200">
        /// Задание успешно найдено и возвращено.
        /// </response>
        /// <response code="404">
        /// Задание с указанным идентификатором не найдено.
        /// </response>
        [HttpGet("{id}")]
        [ProducesResponseType(typeof(CourseworkAssignment), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetById(int id)
        {
            var assignment = await _context.CourseworkAssignments
                .AsNoTracking()
                .FirstOrDefaultAsync(x => x.AssignmentId == id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });

            return Ok(assignment);
        }

        /// <summary>
        /// Получает список заданий, созданных определённым преподавателем.
        /// </summary>
        /// <param name="teacherId">
        /// Уникальный идентификатор преподавателя.
        /// </param>
        /// <returns>
        /// Список заданий, принадлежащих указанному преподавателю.
        /// </returns>
        /// <response code="200">
        /// Список заданий успешно получен.
        /// Если у преподавателя нет заданий, возвращается пустой список.
        /// </response>
        [HttpGet("teacher/{teacherId}")]
        [ProducesResponseType(typeof(IEnumerable<CourseworkAssignment>), StatusCodes.Status200OK)]
        public async Task<IActionResult> GetByTeacher(int teacherId)
        {
            var assignments = await _context.CourseworkAssignments
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId)
                .ToListAsync();

            return Ok(assignments);
        }

        /// <summary>
        /// Создаёт новое задание на выполнение курсовой работы.
        /// </summary>
        /// <remarks>
        /// Получает данные нового задания из объекта CreateAssignmentDto.
        ///
        /// При создании сохраняются идентификаторы преподавателя и дисциплины,
        /// название, описание и срок выполнения задания.
        ///
        /// Дата создания устанавливается автоматически с использованием UTC.
        /// После сохранения возвращается HTTP 201 Created с данными задания
        /// и ссылкой на него.
        /// </remarks>
        /// <param name="dto">
        /// Объект передачи данных, содержащий информацию о новом задании:
        /// идентификатор преподавателя, идентификатор дисциплины,
        /// название, описание и срок выполнения.
        /// </param>
        /// <returns>
        /// Созданное задание.
        /// </returns>
        /// <response code="201">
        /// Задание успешно создано.
        /// </response>
        /// <response code="400">
        /// Переданы некорректные данные запроса.
        /// </response>
        [HttpPost]
        [ProducesResponseType(typeof(CourseworkAssignment), StatusCodes.Status201Created)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Create(CreateAssignmentDto dto)
        {
            var assignment = new CourseworkAssignment
            {
                TeacherId = dto.TeacherId,
                DisciplineId = dto.DisciplineId,
                Title = dto.Title,
                Description = dto.Description,
                DeadlineAt = dto.DeadlineAt,
                CreatedAt = DateTime.UtcNow
            };

            _context.CourseworkAssignments.Add(assignment);

            await _context.SaveChangesAsync();

            return CreatedAtAction(
                nameof(GetById),
                new { id = assignment.AssignmentId },
                assignment);
        }

        /// <summary>
        /// Изменяет информацию о существующем задании.
        /// </summary>
        /// <remarks>
        /// Выполняет поиск задания по идентификатору.
        /// Если задание найдено, обновляет его основные данные:
        /// преподавателя, дисциплину, название, описание и срок выполнения.
        ///
        /// После внесения изменений данные сохраняются в базе данных.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор задания, которое необходимо изменить.
        /// </param>
        /// <param name="dto">
        /// Объект передачи данных с обновлённой информацией о задании.
        /// </param>
        /// <returns>
        /// Обновлённая запись задания.
        /// </returns>
        /// <response code="200">
        /// Задание успешно обновлено.
        /// </response>
        /// <response code="404">
        /// Задание с указанным идентификатором не найдено.
        /// </response>
        /// <response code="400">
        /// Переданы некорректные данные запроса.
        /// </response>
        [HttpPut("{id}")]
        [ProducesResponseType(typeof(CourseworkAssignment), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status400BadRequest)]
        public async Task<IActionResult> Update(int id, UpdateAssignmentDto dto)
        {
            var assignment = await _context.CourseworkAssignments.FindAsync(id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });

            assignment.TeacherId = dto.TeacherId;
            assignment.DisciplineId = dto.DisciplineId;
            assignment.Title = dto.Title;
            assignment.Description = dto.Description;
            assignment.DeadlineAt = dto.DeadlineAt;

            await _context.SaveChangesAsync();

            return Ok(assignment);
        }

        /// <summary>
        /// Удаляет задание по его уникальному идентификатору.
        /// </summary>
        /// <remarks>
        /// Перед удалением проверяется существование задания
        /// и наличие связанных с ним отправленных курсовых работ.
        ///
        /// Если у задания есть отправленные работы, удаление запрещается,
        /// чтобы не нарушить целостность данных.
        ///
        /// Если связанных работ нет, задание удаляется из базы данных.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор задания, которое необходимо удалить.
        /// </param>
        /// <returns>
        /// Результат выполнения операции удаления.
        /// </returns>
        /// <response code="204">
        /// Задание успешно удалено.
        /// Ответ не содержит тела.
        /// </response>
        /// <response code="404">
        /// Задание с указанным идентификатором не найдено.
        /// </response>
        /// <response code="409">
        /// У задания имеются отправленные курсовые работы.
        /// Удаление невозможно.
        /// </response>
        [HttpDelete("{id}")]
        [ProducesResponseType(StatusCodes.Status204NoContent)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        [ProducesResponseType(StatusCodes.Status409Conflict)]
        public async Task<IActionResult> Delete(int id)
        {
            var assignment = await _context.CourseworkAssignments
                .Include(x => x.Submissions)
                .FirstOrDefaultAsync(x => x.AssignmentId == id);

            if (assignment == null)
                return NotFound(new { message = "Задание не найдено" });

            if (assignment.Submissions.Any())
            {
                return Conflict(new
                {
                    message = "Нельзя удалить задание, у которого есть отправленные работы"
                });
            }

            _context.CourseworkAssignments.Remove(assignment);

            await _context.SaveChangesAsync();

            return NoContent();
        }

        /// <summary>
        /// Получает список всех курсовых работ, отправленных на выполнение
        /// определённого задания.
        /// </summary>
        /// <remarks>
        /// Сначала проверяется существование задания с указанным идентификатором.
        ///
        /// Если задание существует, выполняется запрос к таблице
        /// CourseworkSubmissions для получения всех связанных отправок.
        /// </remarks>
        /// <param name="id">
        /// Уникальный идентификатор задания, для которого необходимо
        /// получить список отправленных курсовых работ.
        /// </param>
        /// <returns>
        /// Список отправленных курсовых работ.
        /// </returns>
        /// <response code="200">
        /// Список отправленных работ успешно получен.
        /// Если работ нет, возвращается пустой список.
        /// </response>
        /// <response code="404">
        /// Задание с указанным идентификатором не найдено.
        /// </response>
        [HttpGet("{id}/submissions")]
        [ProducesResponseType(typeof(IEnumerable<CourseworkSubmission>), StatusCodes.Status200OK)]
        [ProducesResponseType(StatusCodes.Status404NotFound)]
        public async Task<IActionResult> GetSubmissions(int id)
        {
            var exists = await _context.CourseworkAssignments
                .AnyAsync(x => x.AssignmentId == id);

            if (!exists)
                return NotFound(new { message = "Задание не найдено" });

            var submissions = await _context.CourseworkSubmissions
                .AsNoTracking()
                .Where(x => x.AssignmentId == id)
                .ToListAsync();

            return Ok(submissions);
        }

        /// <summary>
        /// Получает задания текущего авторизованного преподавателя.
        /// </summary>
        /// <returns>Список заданий с количеством сданных работ.</returns>
        /// <response code="200">Список заданий успешно получен.</response>
        /// <response code="401">Пользователь не авторизован.</response>
        [Authorize(Roles = "Teacher")]
        [HttpGet("my")]
        public async Task<IActionResult> GetMyAssignments()
        {
            var teacherIdClaim = User.FindFirst("teacherId")?.Value;

            if (!int.TryParse(teacherIdClaim, out var teacherId))
                return Unauthorized(new { message = "Не удалось определить преподавателя." });

            var assignments = await _context.CourseworkAssignments
                .AsNoTracking()
                .Where(x => x.TeacherId == teacherId)
                .Select(x => new
                {
                    x.AssignmentId,
                    x.TeacherId,
                    x.DisciplineId,
                    x.Title,
                    x.Description,
                    x.DeadlineAt,
                    x.CreatedAt,
                    SubmissionCount = x.Submissions.Count()
                })
                .ToListAsync();

            return Ok(assignments);
        }
    }
}

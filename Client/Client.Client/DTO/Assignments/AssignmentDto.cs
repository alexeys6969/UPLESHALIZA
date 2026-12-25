namespace WebClient.DTO.Assignments
{
    /// <summary>
    /// DTO для передачи данных о задании на курсовую работу.
    /// </summary>
    public class AssignmentDto
    {
        /// <summary>
        /// Уникальный идентификатор задания.
        /// </summary>
        public int AssignmentId { get; set; }

        /// <summary>
        /// Идентификатор преподавателя.
        /// </summary>
        public int TeacherId { get; set; }

        /// <summary>
        /// Идентификатор дисциплины.
        /// </summary>
        public int DisciplineId { get; set; }

        /// <summary>
        /// Название задания.
        /// </summary>
        public string Title { get; set; } = "";

        /// <summary>
        /// Описание задания.
        /// </summary>
        public string? Description { get; set; }

        /// <summary>
        /// Срок выполнения задания.
        /// </summary>
        public DateTime DeadlineAt { get; set; }

        /// <summary>
        /// Дата создания задания.
        /// </summary>
        public DateTime CreatedAt { get; set; }

        /// <summary>
        /// Количество сданных работ.
        /// </summary>
        public int SubmissionCount { get; set; }
    }
}
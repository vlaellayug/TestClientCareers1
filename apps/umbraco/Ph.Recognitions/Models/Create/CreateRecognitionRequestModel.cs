using System.ComponentModel.DataAnnotations;

namespace Ph.Recognitions.Models.Create
{
    public class CreateRecognitionRequestModel
    {
        [Required]
        [MaxLength(255)]
        public string Name { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Position { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string RecipientsName { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string RecipientsEmail { get; set; } = string.Empty;

        [Required]
        [MaxLength(255)]
        public string Pillar { get; set; } = string.Empty;

        [Required]
        [MaxLength(4000)]
        public string Message { get; set; } = string.Empty;
    }
}

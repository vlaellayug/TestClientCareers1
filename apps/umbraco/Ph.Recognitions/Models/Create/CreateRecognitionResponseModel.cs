namespace Ph.Recognitions.Models.Create
{
    public class CreateRecognitionResponseModel : CreateRecognitionRequestModel
    {
        public int Id { get; set; }

        public DateTime CreatedAt { get; set; }

        public static CreateRecognitionResponseModel Map(Recognition item)
        {
            return new CreateRecognitionResponseModel
            {
                CreatedAt = item.CreatedDate,
                Id = item.Id,
                Message = item.Message,
                Name = item.Name,
                Pillar = item.Pillar,
                Position = item.Position,
                RecipientsEmail = item.RecipientsEmail,
                RecipientsName = item.RecipientsName,
            };
        }
    }
}

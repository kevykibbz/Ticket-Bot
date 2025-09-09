using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketBot.Models
{
    public class Event
    {
        [Key]
        public long EventId { get; set; }
        
        [Required]
        [MaxLength(200)]
        public string Title { get; set; } = string.Empty;
        
        [MaxLength(1000)]
        public string? Description { get; set; }
        
        [Required]
        public DateTime EventDate { get; set; }
        
        [MaxLength(200)]
        public string? Venue { get; set; }
        
        [MaxLength(100)]
        public string? City { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal? MinPrice { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal? MaxPrice { get; set; }
        
        public int TotalSeats { get; set; }
        
        public int AvailableSeats { get; set; }
        
        public bool IsActive { get; set; } = true;
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        public virtual ICollection<Ticket> Tickets { get; set; } = new List<Ticket>();
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<BotAttempt> BotAttempts { get; set; } = new List<BotAttempt>();
    }
}

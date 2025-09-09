using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketBot.Models
{
    public class Ticket
    {
        [Key]
        public long TicketId { get; set; }
        
        [Required]
        public long EventId { get; set; }
        
        [Required]
        public long SeatId { get; set; }
        
        [Required]
        public long BlockId { get; set; }
        
        [MaxLength(50)]
        public string? SeatNumber { get; set; }
        
        [MaxLength(100)]
        public string? BlockName { get; set; }
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "Available"; // Available, Reserved, Sold
        
        public long? UserId { get; set; }
        
        public DateTime? ReservedAt { get; set; }
        
        public DateTime? SoldAt { get; set; }
        
        public DateTime CreatedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime UpdatedAt { get; set; } = DateTime.UtcNow;
        
        // Navigation properties
        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;
        
        public virtual ICollection<CartItem> CartItems { get; set; } = new List<CartItem>();
        public virtual ICollection<BotAttempt> BotAttempts { get; set; } = new List<BotAttempt>();
    }
}

using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;

namespace TicketBot.Models
{
    public class CartItem
    {
        [Key]
        public long CartItemId { get; set; }
        
        [Required]
        public long UserId { get; set; }
        
        [Required]
        public long EventId { get; set; }
        
        [Required]
        public long TicketId { get; set; }
        
        public int Quantity { get; set; } = 1;
        
        [Column(TypeName = "decimal(10,2)")]
        public decimal Price { get; set; }
        
        [Required]
        [MaxLength(50)]
        public string Status { get; set; } = "InCart"; // InCart, Reserved, Purchased, Expired
        
        public DateTime AddedAt { get; set; } = DateTime.UtcNow;
        
        public DateTime? ExpiresAt { get; set; }
        
        [MaxLength(200)]
        public string? Notes { get; set; }
        
        // SignalR specific fields
        [MaxLength(100)]
        public string? SignalRConnectionId { get; set; }
        
        [MaxLength(50)]
        public string? SignalRMethod { get; set; } // AddToCart, RemoveFromCart, etc.
        
        public bool WasAddedViaSignalR { get; set; } = false;
        
        public DateTime? SignalRAttemptAt { get; set; }
        
        // Navigation properties
        [ForeignKey("UserId")]
        public virtual User User { get; set; } = null!;
        
        [ForeignKey("EventId")]
        public virtual Event Event { get; set; } = null!;
        
        [ForeignKey("TicketId")]
        public virtual Ticket Ticket { get; set; } = null!;
    }
}

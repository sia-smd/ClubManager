using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.ComponentModel.DataAnnotations.Schema;
using Microsoft.EntityFrameworkCore;

namespace pool.Models;

public partial class Message
{
    [Key]
    public int Id { get; set; }

    public int SenderId { get; set; }

    public int RecieverId { get; set; }

    public string? TextMessage { get; set; }

    public bool ReadMessage { get; set; }

    public bool? IsActive { get; set; }

    [Column(TypeName = "smalldatetime")]
    public DateTime? CreationDate { get; set; }
}

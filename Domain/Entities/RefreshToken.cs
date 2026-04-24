using System;
using System.Collections.Generic;

namespace Domain.Entities;

public partial class RefreshToken
{
    public Guid Id { get; set; }

    public Guid UserId { get; set; }

    public string Token { get; set; } = null!;

    public DateTime ExpiresAt { get; set; }

    public bool IsUsed { get; set; }

    public bool IsRevoked { get; set; }

    public Guid? ReplacedByToken { get; set; }

    public virtual ICollection<RefreshToken> InverseReplacedByTokenNavigation { get; set; } = new List<RefreshToken>();

    public virtual RefreshToken? ReplacedByTokenNavigation { get; set; }

    public virtual User User { get; set; } = null!;
}

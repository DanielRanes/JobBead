using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class Fav
{
    public int Id { get; set; }

    public int UserId { get; set; }

    public int JobId { get; set; }

    public virtual Job Job { get; set; } = null!;

    public virtual User User { get; set; } = null!;
}

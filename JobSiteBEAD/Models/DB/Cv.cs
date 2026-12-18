using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class Cv
{
    public int Id { get; set; }

    public string? Contacts { get; set; }

    public string? Introduction { get; set; }

    public string? Experience { get; set; }

    public string? Education { get; set; }

    public virtual ICollection<JobApplic> JobApplics { get; set; } = new List<JobApplic>();

    public virtual ICollection<User> Users { get; set; } = new List<User>();
}

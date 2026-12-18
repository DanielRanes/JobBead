using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class Job
{
    public int Id { get; set; }

    public DateOnly Date { get; set; }

    public DateOnly DueDate { get; set; }

    public int? Category { get; set; }

    public string PositionName { get; set; } = null!;

    public string WorkDesc { get; set; } = null!;

    public string CompanyDesc { get; set; } = null!;

    public string Expectations { get; set; } = null!;

    public string Benefs { get; set; } = null!;

    public bool IsActive { get; set; }

    public virtual Category? CategoryNavigation { get; set; }

    public virtual ICollection<Fav> Favs { get; set; } = new List<Fav>();

    public virtual ICollection<JobApplic> JobApplics { get; set; } = new List<JobApplic>();
}

using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class Category
{
    public int Id { get; set; }

    public string Name { get; set; } = null!;

    public virtual ICollection<Job> Jobs { get; set; } = new List<Job>();
}

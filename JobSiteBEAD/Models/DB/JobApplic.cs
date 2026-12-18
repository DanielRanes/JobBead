using System;
using System.Collections.Generic;

namespace JobSiteBEAD.Models.DB;

public partial class JobApplic
{
    public int Id { get; set; }

    public int CvId { get; set; }

    public DateTime ApplicationDate { get; set; }

    public int JobId { get; set; }

    public int Status { get; set; }

    public int Notice { get; set; }

    public virtual Cv Cv { get; set; } = null!;

    public virtual Job Job { get; set; } = null!;
}

using System.ComponentModel;
using System.ComponentModel.DataAnnotations;

namespace MCRA.Utils.Numerics.Intervals {
    public enum BoundType {
        [Display(Name = "Open", ShortName = "Open")]
        [Description("Open interval bound.")]
        Open,
        [Display(Name = "Closed", ShortName = "Closed")]
        [Description("Closed interval bound.")]
        Closed,
    }
}

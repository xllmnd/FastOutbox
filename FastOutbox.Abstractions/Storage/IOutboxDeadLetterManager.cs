using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;

namespace FastOutbox.Abstractions.Storage;

public interface IOutboxDeadLetterManager {
    Task<int> RequeueAsync(int batchSize = 100, CancellationToken cancellationToken = default);
}

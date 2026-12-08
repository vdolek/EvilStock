using Microsoft.Extensions.Options;

namespace EvilBrains.EvilStock.Business.Auth;

// DataAnnotations alone would not reach the nested records; the generated validator follows [ValidateObjectMembers].
[OptionsValidator]
internal sealed partial class AuthOptionsValidator : IValidateOptions<AuthOptions>;

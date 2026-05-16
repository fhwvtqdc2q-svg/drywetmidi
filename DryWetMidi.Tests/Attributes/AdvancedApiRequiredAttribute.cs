using Melanchall.DryWetMidi.Configuration;
using NUnit.Framework;
using NUnit.Framework.Interfaces;
using NUnit.Framework.Internal;
using System;

namespace Melanchall.DryWetMidi.Tests.Attributes
{
    [AttributeUsage(AttributeTargets.Class | AttributeTargets.Method, AllowMultiple = false, Inherited = true)]
    public sealed class AdvancedApiRequiredAttribute : NUnitAttribute, IApplyToTest
    {
        public AdvancedApiRequiredAttribute(bool isRequired = true)
        {
            IsRequired = isRequired;
        }

        public bool IsRequired { get; }

        public void ApplyToTest(Test test)
        {
            if (IsRequired && !LibraryConfiguration.IsAdvancedNativeApiAvailable())
            {
                test.RunState = RunState.Skipped;
                test.Properties.Set(PropertyNames.SkipReason, "Advanced API is not available.");
            }
            else if (!IsRequired && LibraryConfiguration.IsAdvancedNativeApiAvailable())
            {
                test.RunState = RunState.Skipped;
                test.Properties.Set(PropertyNames.SkipReason, "Advanced API is available.");
            }
        }
    }
}

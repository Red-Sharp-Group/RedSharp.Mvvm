using System;
using System.Collections.Generic;
using System.Linq;
using System.Reflection;
using RedSharp.Mvvm.Collections.Interfaces;

namespace RedSharp.Mvvm.Collections.Tests.Interfaces
{
    /// <summary>
    /// Automatically finds interfaces with ambiguous members in the RedSharp.Mvvm.Collections assembly.
    /// </summary>
    /// <remarks>
    /// An interface member is ambiguous when an interface inherits the same-named member from two (or more)
    /// base interfaces that are not related by inheritance, and does not redeclare it with "new".
    /// <br/>Example: an interface inherits <see cref="ICollection{T}"/> and <see cref="IReadOnlyCollection{T}"/>,
    /// then <c>Count</c> can not be used through a variable of this interface (CS0229).
    /// <br/>
    /// <br/>Unlike <see cref="InterfaceMembersUsageTest"/>, this test does not need to be updated:
    /// any new interface of the assembly is checked automatically.
    /// <br/>
    /// <br/>Rules of the check (they repeat the C# member lookup rules):
    /// <br/>- the same member reached by several paths ("diamond") is not a conflict,
    /// e.g. <c>IEnumerable&lt;T&gt;.GetEnumerator</c> comes through both collection branches;
    /// <br/>- a member is hidden by a member with the same signature declared in a derived interface,
    /// e.g. <c>IEnumerable&lt;T&gt;.GetEnumerator</c> hides <c>IEnumerable.GetEnumerator</c>;
    /// <br/>- properties are compared by name only (their types do not matter for the ambiguity),
    /// indexers and methods - by name and parameter types (overloads are not conflicts).
    /// </remarks>
    public class InterfaceAmbiguityTest
    {
        // Intentionally broken interface, used to make sure that the checker really detects the problem
        private interface IAmbiguousList<T> : IList<T>, IReadOnlyList<T>
        { }

        // The same interface with the members redeclared, the checker must not report it
        private interface IFixedList<T> : IList<T>, IReadOnlyList<T>
        {
            new int Count { get; }

            new T this[int index] { get; set; }
        }

        //=======================================================================================================//

        [Test]
        public void FindAmbiguousMembers_AllCollectionInterfaces_NoAmbiguity()
        {
            // Arrange
            var interfaces = typeof(IObservableEnumerable<>).Assembly
                                                             .GetTypes()
                                                             .Where(type => type.IsInterface)
                                                             .ToList();

            // Act
            var problems = interfaces.SelectMany(FindAmbiguousMembers)
                                     .ToList();

            // Assert
            Assert.That(interfaces, Is.Not.Empty);
            Assert.That(problems, Is.Empty, "Redeclare these members with \"new\":" + Environment.NewLine + string.Join(Environment.NewLine, problems));
        }

        [Test]
        public void FindAmbiguousMembers_InterfaceWithoutRedeclaration_ReportsCountAndIndexer()
        {
            // Arrange
            // Act
            var problems = FindAmbiguousMembers(typeof(IAmbiguousList<>));

            // Assert
            Assert.That(problems, Has.Exactly(1).Contains("Count"));
            Assert.That(problems, Has.Exactly(1).Contains("Item"));
        }

        [Test]
        public void FindAmbiguousMembers_InterfaceWithRedeclaration_ReportsNothing()
        {
            // Arrange
            // Act
            var problems = FindAmbiguousMembers(typeof(IFixedList<>));

            // Assert
            Assert.That(problems, Is.Empty);
        }

        //=======================================================================================================//

        /// <summary>
        /// Returns a description for every ambiguous member of the interface
        /// </summary>
        private static IEnumerable<string> FindAmbiguousMembers(Type type)
        {
            var ownMembers = new HashSet<string>(GetDeclaredMembers(type).Select(GetSignature));

            var candidates = type.GetInterfaces()
                                 .SelectMany(baseType => GetDeclaredMembers(baseType).Select(member => (Declarer: baseType, Signature: GetSignature(member))))
                                 .Where(item => !ownMembers.Contains(item.Signature))
                                 .GroupBy(item => item.Signature);

            foreach (var group in candidates)
            {
                var declarers = group.Select(item => item.Declarer)
                                     .Distinct()
                                     .ToList();

                // A member is hidden if a declarer derived from its declarer redeclares it
                var visible = declarers.Where(declarer => !declarers.Any(other => other != declarer && declarer.IsAssignableFrom(other)))
                                       .ToList();

                if (visible.Count > 1)
                    yield return $"{type.Name}: {group.Key} comes from {string.Join(", ", visible.Select(item => item.Name))}";
            }
        }

        /// <summary>
        /// Members declared by the interface itself, accessors are represented by their properties and events
        /// </summary>
        private static IEnumerable<MemberInfo> GetDeclaredMembers(Type type)
        {
            const BindingFlags flags = BindingFlags.Instance | BindingFlags.Public | BindingFlags.DeclaredOnly;

            return type.GetMembers(flags)
                       .Where(member => !(member is MethodInfo method && method.IsSpecialName));
        }

        /// <summary>
        /// The part of the member that the compiler uses to detect ambiguity
        /// </summary>
        private static string GetSignature(MemberInfo member)
        {
            switch (member)
            {
                case PropertyInfo property:
                    var indexParameters = property.GetIndexParameters();

                    return indexParameters.Length == 0
                        ? property.Name
                        : $"{property.Name}[{string.Join(", ", indexParameters.Select(item => item.ParameterType))}]";

                case MethodInfo method:
                    return $"{method.Name}({string.Join(", ", method.GetParameters().Select(item => item.ParameterType))})";

                default:
                    return member.Name;
            }
        }
    }
}

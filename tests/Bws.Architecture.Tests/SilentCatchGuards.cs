using Microsoft.CodeAnalysis;
using Microsoft.CodeAnalysis.CSharp;
using Microsoft.CodeAnalysis.CSharp.Syntax;

namespace Bws.Architecture.Tests;

/// <summary>
/// Counts, file by file, every catch that drops what it caught - neither throwing nor reading the
/// exception - and holds the count exactly.
///
/// Added 2026-09-23 on the owner's decision, after an inventory of the same shape in his Python
/// project. <see cref="BroadCatchGuards"/> already says WHERE a catch-all is allowed, but it finds one
/// by the analyser suppression it needs, and a narrow catch needs none. Measured that day: 50 catch
/// clauses under src/, and 22 of them drop what they caught - every one invisible to every guard in
/// this project, so the twenty-third would arrive in silence.
///
/// <b>Nothing here says any of the 22 is wrong.</b> Most carry a comment arguing for themselves, and a
/// catch that turns a failure into a state the person sees is exactly what rule 8 asks for - this
/// cannot tell that from a catch that hides one, and does not try. It says the next one is a DECISION:
/// either the failure still reaches the person, argued beside the catch and the number here raised on
/// purpose - which is the owner's call, like any ceiling - or it goes where a person can see it.
///
/// <b>A filter that reads the exception does not count as reading it.</b> <c>when (e is IOException)</c>
/// narrows what is caught and says nothing about what happens to it.
/// </summary>
public sealed class SilentCatchGuards
{
    /// <summary>
    /// The floor under the catches read. It catches a scan that read nothing, so it sits well under the
    /// fifty measured on the day rather than on them - a floor at the measurement would redden the day
    /// somebody removes a catch, which is the direction this file asks for.
    /// </summary>
    private const int FewestCatchesRead = 30;

    /// <summary>
    /// Catches that drop what they caught, per file, measured 2026-09-23. Exact: fewer means lower it in
    /// the same change, and a file absent from this list must have none.
    /// </summary>
    private static readonly Dictionary<string, int> Recorded = new(StringComparer.Ordinal)
    {
        ["src/Bws.Cli/Execution.cs"] = 1,
        // Moved, not added: the snapshot's file rules left the command line for the core on 2026-10-14,
        // when the window began reading snapshots, and took the two decoder catches with them - each
        // turns bytes that are not UTF-8 into a fault the person is told about.
        ["src/Bws.Core/Snapshots/SnapshotOnDisk.cs"] = 2,
        // Moved, not added: the machine's environment block left BinaryPathResolver for a file of its
        // own on 2026-10-05 (stability report R-3), taking its one catch with it.
        ["src/Bws.Core/ManagerEnvironment.cs"] = 1,
        ["src/Bws.Core/Querying/QueryPatterns.cs"] = 1,

        // 2026-10-27, logic report R10: the catch of a pattern running out of time moved, unchanged, from
        // QueryValues.cs into the walk's budget, which now asks the pattern. Ran out of time is the answer.
        ["src/Bws.Core/Querying/QueryBudget.cs"] = 1,
        ["src/Bws.Core/Snapshots/AtomicFile.cs"] = 2,

        // One side of a changed recovery or signature in a comparison that is not one - only a damaged file holds
        // that - is answered with null, and both interfaces then show the text as it stands in the file. The
        // difference still reaches the person, only not in words. The recovery's had a copy in each interface
        // from 2026-11-23 (backlog 555) until both came here on 2026-12-23.
        ["src/Bws.Core/Snapshots/EntryDocument.cs"] = 1,
        ["src/Bws.Core/Snapshots/RecoveryDocument.cs"] = 1,

        // 2026-12-01, backlog 556 part (a): the tags and notes file not being there is the answer "nobody
        // has tagged anything on this machine" - absent on every entry, never a failure to say. Every other
        // refusal to open it is caught beside this one WITH its exception and goes into the reading.
        ["src/Bws.Core/Notes/NotesFile.cs"] = 1,

        // 2026-12-02, owner's decision D7: the folder that passed not taking the entry that lets readers
        // without elevation judge it is not a failure of the folder, and the window must not refuse to
        // start over it. Every reader who still cannot judge the folder says so on every entry, and a
        // change of the tags asks for the entry again and refuses when it cannot give it.
        ["src/Bws.Core/AdministratorsFolder.Readers.cs"] = 1,

        // 2026-09-30, stability report D-5, owner's decision that day: the monthly update number
        // refused or unreadable becomes null in the snapshot's metadata - "not known" - and every
        // comparison against that file says so in a line of its own. The failure reaches the person,
        // the reason behind it does not. The key is readable by every account (an assessment, not a
        // measurement), so the branch is expected to stay unreached.
        ["src/Bws.Core/Snapshots/SystemFacts.cs"] = 1,

        // 2026-12-23, the Memory integrity check. DriverHeader.cs: a file that is not a program, or a damaged one, is
        // the answer the row carries in a sentence of its own. WindowsMemoryIntegrityFacts.cs: a driver package that
        // cannot be listed is counted, the count is said beside the answer, and a script asking with --exit-code is
        // told the machine is not all clear.
        ["src/Bws.Core/Tools/DriverHeader.cs"] = 1,
        ["src/Bws.Core/Tools/WindowsMemoryIntegrityFacts.cs"] = 1,

        ["src/Bws.Gui/Elevation.cs"] = 1,

        // 2026-11-17, the settings page (docs/PROJEKT-USTAWIENIA-20261117.md), each argued beside its catch.
        // Languages.cs: a languages folder that cannot be listed offers nothing, and nothing is read from it
        // either, so the window and the page show the same languages. KeptChoices.cs: one read for the early
        // language and for the read before a write - the window reads the same file a moment later and says why
        // it could not, and a write that fails says so itself.
        ["src/Bws.Gui/Languages.cs"] = 1,
        ["src/Bws.Gui/ViewModels/KeptChoices.cs"] = 1,
        ["src/Bws.Gui/ListColumns.cs"] = 3,
        ["src/Bws.Gui/PreferencesFile.cs"] = 2,
        ["src/Bws.Gui/Texts.cs"] = 4,
        ["src/Bws.Gui/ViewModels/Catalogue.Samples.cs"] = 3,

        // 2026-09-23, UX-GUI-004 (c): a hand-over that is not JSON becomes "refused", and the
        // window says so in the status line - the failure reaches the person, not the exception.
        ["src/Bws.Gui/ViewModels/HandOver.cs"] = 1,

        // 2026-12-24, the server for assistants. McpIntake.cs: an app that went away in the middle of a line has
        // closed its side, and so has one the server stopped listening to. Its Next answers null when the app no
        // longer reads, and the server says that in the log. McpWire.cs: a line that is not UTF-8 is answered with a
        // fault of the protocol, and a queue or a pipe that closed ends the connection, which the log says. McpCalls.cs:
        // a call the app itself cancelled gets no answer, as the protocol has it. AssistantWindow.cs: a mutex this
        // process may not open is one a window holds, so the answer is that a proposal waits. AssistantProposal.cs: an
        // argument that is not a proposal, and the window says that it was given one it could not read.
        ["src/Bws.Cli/Mcp/McpIntake.cs"] = 3,
        ["src/Bws.Cli/Mcp/McpWire.cs"] = 3,
        ["src/Bws.Cli/Mcp/McpCalls.cs"] = 1,
        ["src/Bws.Cli/Mcp/AssistantWindow.cs"] = 1,
        ["src/Bws.Core/Assistants/AssistantProposal.cs"] = 1,

        // The same day, the window's side. A mutex this window may not open is one another window holds, and the
        // status line says that a plan is open there. An event this window may not set belongs to a bws of another
        // account, which waits for it with an end and says by itself that it did not hear from the window.
        ["src/Bws.Gui/ProposalDoor.cs"] = 2,
    };

    [Fact]
    public void Every_catch_that_drops_what_it_caught_is_counted_file_by_file()
    {
        var clauses = Sources.Shipped()
            .SelectMany(path => CodeShape.TreeOf(path).GetRoot().DescendantNodes().OfType<CatchClauseSyntax>()
                .Select(clause => (File: CodeShape.NameOf(path), Drops: Catches.Drop(clause))))
            .ToArray();
        var counted = clauses.Where(clause => clause.Drops).GroupBy(clause => clause.File)
            .ToDictionary(group => group.Key, group => group.Count(), StringComparer.Ordinal);
        var wrong = counted.Keys.Union(Recorded.Keys, StringComparer.Ordinal)
            .Where(file => counted.GetValueOrDefault(file) != Recorded.GetValueOrDefault(file))
            .Select(file => $"  {file}: {counted.GetValueOrDefault(file)} in the code, {Recorded.GetValueOrDefault(file)} recorded")
            .ToArray();

        Assert.True(clauses.Length >= FewestCatchesRead, $"The scan read {clauses.Length} catch clauses - it is reading the wrong place.");
        Assert.True(
            wrong.Length == 0,
            "The count of catches that drop what they caught has moved. Fewer: lower the number here in the " +
            "same change. More: a catch neither throws nor reads its exception, which is the shape rule 8 calls " +
            "silence. Either the failure still reaches the person - argue it beside the catch and raise the " +
            "number here on purpose - or send it somewhere a person sees it:" +
            Environment.NewLine + string.Join(Environment.NewLine, wrong));
    }

    [Theory]
    [InlineData("try { } catch (System.IO.IOException) { }", true)]
    [InlineData("try { } catch (System.IO.IOException) { return; }", true)]
    [InlineData("try { } catch (System.Exception e) when (e is System.IO.IOException) { return; }", true)]
    [InlineData("try { } catch (System.IO.IOException e) { Report(e); }", false)]
    [InlineData("try { } catch (System.IO.IOException) { throw; }", false)]
    [InlineData("try { } catch { throw new System.InvalidOperationException(); }", false)]
    [InlineData("try { } catch (System.IO.IOException) { System.Action later = () => throw new System.Exception(); }", true)]
    [InlineData("try { } catch (System.IO.IOException) { void Later() => throw new System.Exception(); }", true)]
    [InlineData("try { } catch (System.IO.IOException e) { void Show(string e) => Report(e); }", true)]
    [InlineData("try { } catch (System.IO.IOException e) { Later(() => Report(e)); }", false)]
    public void A_catch_drops_what_it_caught_only_when_it_neither_throws_nor_reads_it(string code, bool drops)
    {
        var clause = CSharpSyntaxTree.ParseText($"class C {{ void M() {{ {code} }} }}", CodeShape.Language, cancellationToken: TestContext.Current.CancellationToken)
            .GetRoot(TestContext.Current.CancellationToken).DescendantNodes().OfType<CatchClauseSyntax>().Single();

        Assert.Equal(drops, Catches.Drop(clause));
    }
}

/// <summary>
/// What a catch clause does with what it caught, read from the syntax tree.
///
/// <b>A nested function belongs to itself, not to the catch</b> - the review of the pull request that
/// brought this found it. A throw inside a lambda or a local function throws when that function runs,
/// which may be never, so it is not the catch throwing. And a nested function whose parameter has the
/// caught name reads its own parameter. A lambda that only captures the exception still reads it.
/// </summary>
internal static class Catches
{
    /// <summary>Whether the clause neither throws nor reads the exception in its body.</summary>
    internal static bool Drop(CatchClauseSyntax clause) => !Throws(clause.Block) && !Reads(clause);

    private static bool Throws(BlockSyntax body) =>
        body.DescendantNodes(node => !IsNestedFunction(node))
            .Any(node => node is ThrowStatementSyntax or ThrowExpressionSyntax);

    private static bool Reads(CatchClauseSyntax clause) =>
        clause.Declaration?.Identifier.ValueText is { Length: > 0 } caught
        && clause.Block.DescendantNodes(node => !Shadows(node, caught))
            .OfType<IdentifierNameSyntax>().Any(name => name.Identifier.ValueText == caught);

    private static bool IsNestedFunction(SyntaxNode node) =>
        node is AnonymousFunctionExpressionSyntax or LocalFunctionStatementSyntax;

    private static bool Shadows(SyntaxNode node, string caught) => node switch
    {
        LocalFunctionStatementSyntax local => local.ParameterList.Parameters.Any(parameter => parameter.Identifier.ValueText == caught),
        SimpleLambdaExpressionSyntax lambda => lambda.Parameter.Identifier.ValueText == caught,
        ParenthesizedLambdaExpressionSyntax lambda => lambda.ParameterList.Parameters.Any(parameter => parameter.Identifier.ValueText == caught),
        AnonymousMethodExpressionSyntax method => method.ParameterList?.Parameters.Any(parameter => parameter.Identifier.ValueText == caught) == true,
        _ => false,
    };
}

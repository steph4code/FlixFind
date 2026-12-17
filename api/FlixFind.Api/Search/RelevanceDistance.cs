using System.Linq.Expressions;
using FlixFind.Data.Entities;
using Pgvector;
using Pgvector.EntityFrameworkCore;

namespace FlixFind.Api.Search;

/// <summary>A search title with the number it is ranked by (lower is better). Only ever built inside a query.</summary>
public sealed class Scored
{
    public Title Title { get; set; } = null!;
    public double Score { get; set; }
}

/// <summary>
/// Builds the pieces of the relevance score as expressions EF turns into SQL: the cosine distance to what was asked
/// for, and the sum of that with the boosts. Expressions rather than a query vector because a title only has to be
/// close to ONE of the reference titles; averaging them would aim between them and match none.
/// </summary>
public static class RelevanceDistance
{
    private static readonly Expression<Func<Title, HalfVector, double>> CosineDistance = (t, v) => t.Embedding!.CosineDistance(v);
    private static readonly System.Reflection.MethodInfo Min = typeof(Math).GetMethod(nameof(Math.Min), [typeof(double), typeof(double)])!;

    /// <summary>
    /// How far a title is from the request: the distance to the text, the distance to the NEAREST reference, or the two
    /// blended by weight when there are both. Null when there is neither, or when both weights are zero.
    /// </summary>
    public static Expression<Func<Title, double>>? Build(HalfVector? text, IReadOnlyList<HalfVector> references, double textWeight, double referenceWeight)
    {
        var t = Expression.Parameter(typeof(Title), "t");

        var textTerm = text is null ? null : DistanceTo(t, text);
        Expression? referenceTerm = null;
        foreach (var reference in references)
        {
            var distance = DistanceTo(t, reference);
            referenceTerm = referenceTerm is null ? distance : Expression.Call(Min, referenceTerm, distance);
        }

        Expression? body;
        if (textTerm is not null && referenceTerm is not null)
        {
            var total = textWeight + referenceWeight;
            if (total <= 0) return null;
            body = Expression.Add(
                Expression.Multiply(Expression.Constant(textWeight / total), textTerm),
                Expression.Multiply(Expression.Constant(referenceWeight / total), referenceTerm));
        }
        else
        {
            body = textTerm ?? referenceTerm;
        }

        return body is null ? null : Expression.Lambda<Func<Title, double>>(body, t);
    }

    /// <summary>One lambda that adds the others up.</summary>
    public static Expression<Func<Title, double>> Sum(IEnumerable<Expression<Func<Title, double>>> parts)
    {
        var t = Expression.Parameter(typeof(Title), "t");
        Expression? sum = null;
        foreach (var part in parts)
        {
            var body = Substitute(part.Body, part.Parameters[0], t);
            sum = sum is null ? body : Expression.Add(sum, body);
        }
        return Expression.Lambda<Func<Title, double>>(sum ?? Expression.Constant(0.0), t);
    }

    /// <summary>Turns a score into a projection from a title to the title and its score.</summary>
    public static Expression<Func<Title, Scored>> ToScored(Expression<Func<Title, double>> score)
    {
        var t = score.Parameters[0];
        return Expression.Lambda<Func<Title, Scored>>(
            Expression.MemberInit(
                Expression.New(typeof(Scored)),
                Expression.Bind(typeof(Scored).GetProperty(nameof(Scored.Title))!, t),
                Expression.Bind(typeof(Scored).GetProperty(nameof(Scored.Score))!, score.Body)),
            t);
    }

    private static Expression DistanceTo(ParameterExpression title, HalfVector vector)
    {
        // The vector is read from a property of a holder, the same shape as a captured variable, so EF sends it as a parameter.
        var holder = Expression.Property(Expression.Constant(new VectorHolder(vector)), nameof(VectorHolder.Value));
        return new Substituter(new Dictionary<Expression, Expression>
        {
            [CosineDistance.Parameters[0]] = title,
            [CosineDistance.Parameters[1]] = holder,
        }).Visit(CosineDistance.Body)!;
    }

    private static Expression Substitute(Expression body, ParameterExpression from, ParameterExpression to) =>
        new Substituter(new Dictionary<Expression, Expression> { [from] = to }).Visit(body)!;

    private sealed class VectorHolder(HalfVector value)
    {
        public HalfVector Value { get; } = value;
    }

    private sealed class Substituter(Dictionary<Expression, Expression> replacements) : ExpressionVisitor
    {
        public override Expression? Visit(Expression? node) =>
            node is not null && replacements.TryGetValue(node, out var replacement) ? replacement : base.Visit(node);
    }
}

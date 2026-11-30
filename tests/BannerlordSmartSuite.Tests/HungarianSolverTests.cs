using System;
using System.Collections.Generic;
using BannerlordSmartSuite.Core.Algorithms;
using Xunit;

namespace BannerlordSmartSuite.Tests
{
    public class HungarianSolverTests
    {
        [Fact]
        public void SolveMaxAssignment_SquareMatrix_FindsGlobalOptimumOverGreedy()
        {
            float[,] scores =
            {
                { 10f, 9f, 1f },
                { 10f, 1f, 1f },
                { 1f,  1f, 5f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 3, 3);

            Assert.Equal(new[] { 1, 0, 2 }, result);
            float total = scores[0, result[0]] + scores[1, result[1]] + scores[2, result[2]];
            Assert.Equal(24f, total);
        }

        [Fact]
        public void SolveMaxAssignment_MoreRowsThanCols_AssignsBestRowsAndLeavesOthersUnassigned()
        {
            float[,] scores =
            {
                { 5f, 2f },
                { 9f, 8f },
                { 3f, 7f },
                { 1f, 1f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 4, 2);

            Assert.Equal(4, result.Length);
            Assert.Equal(-1, result[0]);
            Assert.Equal(0, result[1]);
            Assert.Equal(1, result[2]);
            Assert.Equal(-1, result[3]);
        }

        [Fact]
        public void SolveMaxAssignment_MoreColsThanRows_AssignsAllRowsToOptimalDistinctCols()
        {
            float[,] scores =
            {
                { 2f, 10f, 4f, 8f },
                { 1f, 9f,  3f, 7f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 2, 4);

            Assert.Equal(2, result.Length);
            Assert.NotEqual(result[0], result[1]);
            float total = scores[0, result[0]] + scores[1, result[1]];
            Assert.Equal(17f, total);
        }

        [Fact]
        public void SolveMaxAssignment_ZeroScore_IsValidAssignment()
        {
            float[,] scores =
            {
                { 0f, -1f },
                { -1f, 0f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 2, 2);

            Assert.Equal(new[] { 0, 1 }, result);
        }

        [Fact]
        public void SolveMaxAssignment_NegativeForbiddenScores_NeverAssigned()
        {
            float[,] scores =
            {
                { 10f, -5f },
                { -1f, -2f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 2, 2);

            Assert.Equal(0, result[0]);
            Assert.Equal(-1, result[1]);
        }

        [Fact]
        public void SolveMaxAssignment_AllForbidden_ReturnsAllUnassigned()
        {
            float[,] scores =
            {
                { -1f, -10f },
                { -3f, -0.1f }
            };

            int[] result = HungarianSolver.SolveMaxAssignment(scores, 2, 2);

            Assert.Equal(new[] { -1, -1 }, result);
        }

        [Fact]
        public void SolveMaxAssignment_EmptyDimensions_ReturnsExpectedArrays()
        {
            float[,] dummy = new float[1, 1];

            Assert.Empty(HungarianSolver.SolveMaxAssignment(dummy, 0, 3));
            Assert.Empty(HungarianSolver.SolveMaxAssignment(dummy, -1, 2));
            Assert.Equal(new[] { -1, -1 }, HungarianSolver.SolveMaxAssignment(dummy, 2, 0));
        }

        [Fact]
        public void SolveMaxAssignment_NullMatrix_ThrowsArgumentNullException()
        {
            Assert.Throws<ArgumentNullException>(() => HungarianSolver.SolveMaxAssignment(null, 2, 2));
        }
    }
}

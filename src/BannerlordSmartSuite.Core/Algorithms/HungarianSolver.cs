using System;

namespace BannerlordSmartSuite.Core.Algorithms
{
    public static class HungarianSolver
    {
        /// <summary>
        /// Solves the maximum-weight bipartite assignment for <paramref name="nRows"/> rows and
        /// <paramref name="nCols"/> columns using the O(n^3) Hungarian algorithm.
        /// Entries below <paramref name="minValidScore"/> are treated as forbidden; rows assigned
        /// to forbidden or dummy columns return -1.
        /// </summary>
        public static int[] SolveMaxAssignment(float[,] scoreMatrix, int nRows, int nCols, float minValidScore = 0f)
        {
            if (scoreMatrix == null)
            {
                throw new ArgumentNullException(nameof(scoreMatrix));
            }
            if (nRows <= 0)
            {
                return Array.Empty<int>();
            }

            int[] result = new int[nRows];
            for (int r = 0; r < nRows; r++)
            {
                result[r] = -1;
            }

            if (nCols <= 0)
            {
                return result;
            }

            if (nRows > scoreMatrix.GetLength(0))
            {
                throw new ArgumentOutOfRangeException(nameof(nRows), "nRows exceeds scoreMatrix first dimension.");
            }
            if (nCols > scoreMatrix.GetLength(1))
            {
                throw new ArgumentOutOfRangeException(nameof(nCols), "nCols exceeds scoreMatrix second dimension.");
            }

            if (float.IsNaN(minValidScore) || float.IsInfinity(minValidScore))
            {
                return result;
            }

            float maxVal = minValidScore;
            for (int r = 0; r < nRows; r++)
            {
                for (int c = 0; c < nCols; c++)
                {
                    float s = scoreMatrix[r, c];
                    if (IsValidScore(s, minValidScore) && s > maxVal)
                    {
                        maxVal = s;
                    }
                }
            }

            int dim = Math.Max(nRows, nCols);
            double scoreRange = Math.Max(1.0, (double)maxVal - (double)minValidScore);
            double forbiddenCost = (scoreRange * dim) + 100000.0;
            double[,] cost = new double[dim, dim];

            for (int r = 0; r < dim; r++)
            {
                for (int c = 0; c < dim; c++)
                {
                    if (r >= nRows)
                    {
                        // Uniform zero cost on dummy rows avoids biasing real row assignments.
                        cost[r, c] = 0.0;
                    }
                    else if (c >= nCols)
                    {
                        // Dummy columns match forbidden real edges so any valid real edge is preferred.
                        cost[r, c] = forbiddenCost;
                    }
                    else
                    {
                        float s = scoreMatrix[r, c];
                        cost[r, c] = IsValidScore(s, minValidScore) ? (double)maxVal - s : forbiddenCost;
                    }
                }
            }

            double[] u = new double[dim + 1];
            double[] v = new double[dim + 1];
            int[] p = new int[dim + 1];
            int[] way = new int[dim + 1];
            double[] minv = new double[dim + 1];
            bool[] used = new bool[dim + 1];

            for (int i = 1; i <= dim; i++)
            {
                p[0] = i;
                int j0 = 0;
                for (int j = 0; j <= dim; j++)
                {
                    minv[j] = double.PositiveInfinity;
                    used[j] = false;
                }

                do
                {
                    used[j0] = true;
                    int i0 = p[j0];
                    double delta = double.PositiveInfinity;
                    int j1 = 0;

                    for (int j = 1; j <= dim; j++)
                    {
                        if (!used[j])
                        {
                            double cur = cost[i0 - 1, j - 1] - u[i0] - v[j];
                            if (cur < minv[j])
                            {
                                minv[j] = cur;
                                way[j] = j0;
                            }
                            if (minv[j] < delta)
                            {
                                delta = minv[j];
                                j1 = j;
                            }
                        }
                    }

                    for (int j = 0; j <= dim; j++)
                    {
                        if (used[j])
                        {
                            u[p[j]] += delta;
                            v[j] -= delta;
                        }
                        else
                        {
                            minv[j] -= delta;
                        }
                    }

                    j0 = j1;
                } while (p[j0] != 0);

                do
                {
                    int j1 = way[j0];
                    p[j0] = p[j1];
                    j0 = j1;
                } while (j0 != 0);
            }

            for (int j = 1; j <= dim; j++)
            {
                int r = p[j] - 1;
                int c = j - 1;
                if (r >= 0 && r < nRows && c < nCols && IsValidScore(scoreMatrix[r, c], minValidScore))
                {
                    result[r] = c;
                }
            }

            return result;
        }

        private static bool IsValidScore(float score, float minValidScore)
        {
            return !float.IsNaN(score) && !float.IsInfinity(score) && score >= minValidScore;
        }
    }
}

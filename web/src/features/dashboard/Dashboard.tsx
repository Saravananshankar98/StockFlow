import { useState } from "react";
import { Link } from "react-router-dom";
import {
  Paper,
  Button,
  TextField,
  Alert,
  Skeleton,
  MenuItem,
} from "@mui/material";
import {
  ResponsiveContainer,
  BarChart,
  Bar,
  CartesianGrid,
  XAxis,
  YAxis,
  Tooltip,
  Legend,
} from "recharts";
import { api, money, title, errorText } from "../../services/api";
import { Grid, csv } from "../Records";
import dayjs from "dayjs";
export default function Dashboard({
  reports,
  edit,
}: {
  reports: boolean;
  edit: boolean;
}) {
  const [from, start] = useState(
    dayjs().subtract(5, "month").startOf("month").format("YYYY-MM-DD"),
  );
  const [to, end] = useState(dayjs().format("YYYY-MM-DD"));
  const [category, set] = useState("");
  const categories = api.useListQuery("categories?size=200");
  const { currentData: d, error } = api.useSummaryQuery(
    "?from=" +
      from +
      "&to=" +
      dayjs(to).add(1, "day").format("YYYY-MM-DD") +
      "&category=" +
      category,
  );
  return (
    <>
      <div className="bar">
        <h1>{reports ? "Reports" : "Dashboard"}</h1>
        {edit && (
          <Button variant="contained" component={Link} to="/sales-orders">
            Sales orders →
          </Button>
        )}
      </div>
      <div className="bar">
        <TextField
          size="small"
          type="date"
          label="From"
          value={from}
          onChange={(e) => start(e.target.value)}
        />
        <TextField
          size="small"
          type="date"
          label="Through"
          value={to}
          onChange={(e) => end(e.target.value)}
        />
        <TextField
          size="small"
          select
          label="Category"
          value={category}
          onChange={(e) => set(e.target.value)}
        >
          <MenuItem value="">All</MenuItem>
          {categories.data?.items.map((c) => (
            <MenuItem key={String(c.id)} value={Number(c.id)}>
              {String(c.name)}
            </MenuItem>
          ))}
        </TextField>
        <Button onClick={() => print()}>Print</Button>
        <Button component={Link} to="/inventory">
          Inventory valuation
        </Button>
      </div>
      {error ? (
        <Alert severity="error">{errorText(error)}</Alert>
      ) : !d ? (
        <Skeleton height={280} />
      ) : (
        <>
          <div className="metrics">
            {Object.entries(d.metrics).map(([k, v]) => (
              <Paper key={k}>
                <small>{title(k)}</small>
                <h2>
                  {["monthlySales", "stockValue"].includes(k) ? money(v) : v}
                </h2>
              </Paper>
            ))}
          </div>
          <div className="panels">
            {(
              [
                "trend",
                "breakdown",
                "top",
                "statuses",
                "alerts",
                "recent",
                "movements",
                "suppliers",
              ] as const
            ).map((key, i) => {
              const rows = d[key];
              return (
                <Paper key={key} className="panel">
                  <div className="bar">
                    <b>
                      {
                        [
                          "Sales vs purchases · INR",
                          "Stock by category",
                          "Best sellers",
                          "Order status",
                          "Low stock",
                          "Recent orders",
                          "Stock movements",
                          "Supplier purchases",
                        ][i]
                      }
                    </b>
                    {reports && !!rows.length && (
                      <Button onClick={() => csv(rows, key)}>CSV</Button>
                    )}
                  </div>
                  {i < 4 && !!rows.length && (
                    <ResponsiveContainer width="100%" height={240}>
                      <BarChart data={rows}>
                        <CartesianGrid vertical={false} stroke="#94a3b830" />
                        <XAxis dataKey="name" fontSize={10} />
                        <YAxis width={55} fontSize={11} />
                        <Tooltip />
                        <Legend />
                        {Object.keys(rows[0])
                          .slice(1)
                          .map((k, j) => (
                            <Bar
                              key={k}
                              dataKey={k}
                              fill={j ? "#14b8a6" : "#2563eb"}
                              radius={[5, 5, 0, 0]}
                            />
                          ))}
                      </BarChart>
                    </ResponsiveContainer>
                  )}
                  {(reports || i >= 4 || !rows.length) && (
                    <Grid
                      rows={rows}
                      columns={
                        key === "alerts"
                          ? ["name", "stock", "reorder"]
                          : undefined
                      }
                    />
                  )}
                </Paper>
              );
            })}
          </div>
        </>
      )}
    </>
  );
}

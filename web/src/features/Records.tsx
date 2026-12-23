import { useState, useEffect } from "react";
import {
  Button,
  Dialog,
  DialogContent,
  TextField,
  MenuItem,
  Alert,
  Snackbar,
  Paper,
  Chip,
  Skeleton,
  TablePagination,
} from "@mui/material";
import {
  api,
  type Row,
  type Line,
  manager,
  errorText,
  title,
  money,
  store,
} from "../services/api";
import { object, string, number } from "yup";
import dayjs from "dayjs";
export function total(lines: Line[], tax: number, discount: number) {
  return (
    lines.reduce((sum, l) => sum + l.quantity * l.price, 0) + tax - discount
  );
}
export const productSchema = object({
  name: string().trim().required(),
  sku: string().trim().required(),
  price: number().min(0).required(),
  cost: number().min(0).required(),
  stock: number().integer().min(0).required(),
  reorder: number().integer().min(0).required(),
});
export function csv(rows: Row[], name: string) {
  const keys = Object.keys(rows[0]).filter((k) => k !== "version");
  const quote = (v: unknown) =>
    '"' +
    String(v ?? "")
      .replace(/^[\s]*[=+@-]/, "'$&")
      .replaceAll('"', '""') +
    '"';
  const blob = new Blob(
    [
      "\ufeff",
      keys.join(","),
      "\r\n",
      rows
        .map((r) =>
          keys
            .map((k) =>
              quote(Array.isArray(r[k]) ? JSON.stringify(r[k]) : r[k]),
            )
            .join(","),
        )
        .join("\r\n"),
    ],
    { type: "text/csv" },
  );
  const a = document.createElement("a");
  a.download = name + ".csv";
  a.href = URL.createObjectURL(blob);
  a.click();
  setTimeout(() => URL.revokeObjectURL(a.href), 5000);
}
export function Grid({
  rows,
  columns,
  select,
}: {
  rows: Row[];
  columns?: string[];
  select?: (r: Row) => void;
}) {
  if (!rows.length) return <p>No matching records</p>;
  const keys = columns || Object.keys(rows[0]);
  return (
    <div style={{ overflowX: "auto" }}>
      <table>
        <thead>
          <tr>
            {keys.map((k) => (
              <th key={k}>{title(k)}</th>
            ))}
          </tr>
        </thead>
        <tbody>
          {rows.map((r, i) => (
            <tr key={i}>
              {keys.map((k, j) => {
                const v = r[k];
                return (
                  <td key={k}>
                    {j === 0 && select ? (
                      <Button onClick={() => select(r)}>{String(v)}</Button>
                    ) : k === "status" || k === "active" ? (
                      <Chip
                        size="small"
                        label={
                          k === "active"
                            ? v
                              ? "Active"
                              : "Inactive"
                            : String(v)
                        }
                        color={
                          v === true ||
                          ["Completed", "Received"].includes(String(v))
                            ? "success"
                            : "default"
                        }
                      />
                    ) : k === "stock" && Number(v) <= Number(r.reorder) ? (
                      <Chip size="small" color="warning" label={String(v)} />
                    ) : [
                        "price",
                        "cost",
                        "value",
                        "total",
                        "purchases",
                      ].includes(k) ? (
                      money(Number(v))
                    ) : k === "createdAt" ? (
                      dayjs(String(v)).format("DD MMM YYYY")
                    ) : (
                      String(v ?? "")
                    )}
                  </td>
                );
              })}
            </tr>
          ))}
        </tbody>
      </table>
    </div>
  );
}
const fields: Record<string, string> = {
  products:
    "name sku categoryId supplierId description cost price stock reorder unit active",
  categories: "name description active",
  suppliers:
    "name code email phone contactPerson address city state country taxNumber active",
  customers: "name code email phone address shippingAddress active",
  users: "displayName email password role active",
  inventory: "quantity reason",
};
const columns: Record<string, string[]> = {
  products: ["name", "sku", "stock", "price", "reorder", "active"],
  inventory: ["name", "sku", "stock", "unit", "cost", "value"],
  users: ["displayName", "email", "role", "active"],
};
const numeric =
  "categoryId supplierId partnerId cost price stock reorder tax discount quantity".split(
    " ",
  );
export default function Records({
  path,
  role,
}: {
  path: string;
  role: string;
}) {
  const url = path === "stock-movements" ? "inventory/transactions" : path;
  const order = path.endsWith("orders"),
    buy = path === "purchase-orders",
    stock = path === "inventory",
    edit = manager(role);
  const params = new URLSearchParams(location.search);
  const [q, search] = useState(params.get("q") || ""),
    [query, debounce] = useState(q);
  const [filters, filter] = useState<Record<string, string>>({
    product: params.get("product") || "",
    partner: params.get("partner") || "",
    supplier: params.get("supplier") || "",
    status: params.get("status") || "",
  });
  const [page, paginate] = useState(0),
    [row, set] = useState<Row | null>(null),
    [editing, enable] = useState(false);
  const [error, fail] = useState(""),
    [message, notify] = useState("");
  useEffect(() => {
    const t = setTimeout(() => {
      debounce(q);
      paginate(0);
    }, 300);
    return () => clearTimeout(t);
  }, [q]);
  const base =
    url +
    "?q=" +
    encodeURIComponent(query) +
    "&" +
    new URLSearchParams(Object.entries(filters).filter(([, v]) => v));
  const result = api.useListQuery(base + "&page=" + (page + 1));
  const [save, state] = api.useSaveMutation();
  const products =
    api.useListQuery("products?size=200", { skip: !order }).data?.items || [];
  const categories = api.useListQuery("categories?size=200").data?.items || [];
  const suppliers = api.useListQuery("suppliers?size=200").data?.items || [];
  const customers =
    api.useListQuery("customers?size=200", { skip: !order || buy }).data
      ?.items || [];
  const choices: Record<string, Row[]> = {
    categoryId: categories,
    supplierId: suppliers,
    partnerId: buy ? suppliers : customers,
    active: [
      { id: "true", name: "Active" },
      { id: "false", name: "Inactive" },
    ],
    payment: ["Paid", "Unpaid", "Partial"].map((id) => ({ id, name: id })),
    role: ["Admin", "Manager", "Staff"].map((id) => ({ id, name: id })),
  };
  const lines = (row?.items || []) as Line[];
  function open(r: Row, editable = false) {
    fail("");
    enable(editable);
    set(r);
  }
  function change(k: string, v: Row[string]) {
    set({ ...row, [k]: v, ...(k === "partnerId" && buy ? { items: [] } : {}) });
  }
  async function submit(step = "") {
    if (!row || (step && !confirm(title(step) + " this record?"))) return;
    try {
      if (!step && path === "products") await productSchema.validate(row);
      const body = stock
        ? { productId: row.id, quantity: row.quantity, reason: row.reason }
        : row;
      const endpoint = stock
        ? "inventory/adjustments"
        : url +
          (row.id ? "/" + row.id : "") +
          (step && step !== "delete" ? "/" + step : "");
      await save({
        url: endpoint,
        method:
          step === "delete"
            ? "DELETE"
            : !step && row.id && !stock
              ? "PUT"
              : "POST",
        body: step ? undefined : body,
      }).unwrap();
      set(null);
      notify("Changes saved");
    } catch (e) {
      fail(e instanceof Error ? e.message : errorText(e));
    }
  }
  const steps: Record<string, string[]> = {
    Draft: [buy ? "submit" : "confirm", "cancel"],
    "Pending Approval": ["approve", "cancel"],
    Approved: ["receive", "cancel"],
    Confirmed: ["complete", "cancel"],
  };
  const options: Record<string, string[]> = {
    status: order
      ? [
          "Draft",
          ...(buy
            ? ["Pending Approval", "Approved", "Received"]
            : ["Confirmed", "Completed"]),
          "Cancelled",
        ]
      : [
          "Active",
          "Inactive",
          ...(stock || path === "products" ? ["Low", "Out"] : []),
        ],
  };
  if (stock || path === "products")
    Object.assign(options, {
      sort: ["name", "sku", "stock"],
      category: categories.map((r) => r.id + ": " + r.name),
      supplier: suppliers.map((r) => r.id + ": " + r.name),
    });
  if (order)
    options.partner = (buy ? suppliers : customers).map(
      (r) => r.id + ": " + r.name,
    );
  const canCreate = order ? role !== "Viewer" : edit && fields[path] && !stock;
  const orderFields =
    "partnerId " + (buy ? "expected" : "payment") + " notes tax discount";
  return (
    <>
      <div className="bar">
        <h1>{title(path)}</h1>
        {canCreate && (
          <Button
            variant="contained"
            onClick={() =>
              open(
                order
                  ? {
                      items: [],
                      tax: 0,
                      discount: 0,
                      ...(!buy ? { payment: "Unpaid" } : {}),
                    }
                  : path === "products"
                    ? { active: true, stock: 0, reorder: 0, unit: "pcs" }
                    : { active: true },
                true,
              )
            }
          >
            + New {order ? "draft" : path.slice(0, -1)}
          </Button>
        )}
      </div>
      <Paper className="panel">
        <div className="bar">
          <TextField
            size="small"
            label="Search"
            value={q}
            onChange={(e) => search(e.target.value)}
          />
          {(order || (fields[path] && path !== "users")) &&
            Object.entries(options).map(([k, list]) => (
              <TextField
                key={k}
                size="small"
                select
                label={title(k)}
                value={filters[k] || ""}
                onChange={(e) => {
                  filter({ ...filters, [k]: e.target.value });
                  paginate(0);
                }}
              >
                <MenuItem value="">All</MenuItem>
                {list.map((s) => (
                  <MenuItem key={s} value={s.split(":")[0]}>
                    {s}
                  </MenuItem>
                ))}
              </TextField>
            ))}
          <Button
            disabled={!result.data?.total}
            onClick={async () => {
              try {
                const rows: Row[] = [];
                for (
                  let i = 1;
                  i <= Math.ceil((result.data?.total || 0) / 200);
                  i++
                )
                  rows.push(
                    ...(
                      await store
                        .dispatch(
                          api.endpoints.list.initiate(
                            base + "&size=200&page=" + i,
                            { subscribe: false, forceRefetch: true },
                          ),
                        )
                        .unwrap()
                    ).items,
                  );
                csv(rows, path);
              } catch {
                notify("Export failed");
              }
            }}
          >
            Export CSV
          </Button>
          <Button onClick={() => print()}>Print</Button>
        </div>
        {result.isFetching ? (
          <Skeleton height={200} />
        ) : result.error ? (
          <Alert severity="error">{errorText(result.error)}</Alert>
        ) : (
          <Grid
            rows={result.data?.items || []}
            columns={
              order
                ? ["number", "status", "total", "createdAt", "notes"]
                : columns[path]
            }
            select={fields[path] || order ? (r) => open(r) : undefined}
          />
        )}
        {path !== "users" && (
          <TablePagination
            component="div"
            count={result.data?.total || 0}
            rowsPerPage={20}
            rowsPerPageOptions={[20]}
            page={page}
            onPageChange={(_, p) => paginate(p)}
          />
        )}
      </Paper>
      <Dialog fullWidth maxWidth="md" open={!!row} onClose={() => set(null)}>
        {row && (
          <DialogContent>
            <h2>
              {String(row.number || row.name || title(path))}{" "}
              {String(row.status || "")}
            </h2>
            {error && <Alert severity="error">{error}</Alert>}
            <form
              onSubmit={(e) => {
                e.preventDefault();
                submit();
              }}
            >
              <div className="fields">
                {(order
                  ? orderFields
                  : stock && !editing
                    ? fields.products
                    : fields[path] || ""
                )
                  .split(" ")
                  .filter((k) => k && !(k === "password" && row.id))
                  .map((k) => (
                    <TextField
                      key={k}
                      size="small"
                      select={!!choices[k]}
                      label={
                        k === "partnerId"
                          ? buy
                            ? "Supplier"
                            : "Customer"
                          : title(k)
                      }
                      disabled={
                        !editing ||
                        (!!row.id &&
                          (k === "stock" ||
                            (path === "users" && k === "email")))
                      }
                      required={[
                        "name",
                        "sku",
                        "code",
                        "email",
                        "partnerId",
                        "categoryId",
                        "supplierId",
                        "reason",
                        "quantity",
                        "password",
                        "displayName",
                        "role",
                      ].includes(k)}
                      type={
                        numeric.includes(k) && !choices[k]
                          ? "number"
                          : k === "expected"
                            ? "date"
                            : k === "password"
                              ? "password"
                              : "text"
                      }
                      slotProps={{
                        inputLabel: { shrink: true },
                        htmlInput: { step: "any" },
                      }}
                      value={
                        k === "expected"
                          ? String(row[k] || "").slice(0, 10)
                          : String(row[k] ?? "")
                      }
                      onChange={(e) =>
                        change(
                          k,
                          k === "active"
                            ? e.target.value === "true"
                            : numeric.includes(k)
                              ? Number(e.target.value)
                              : k === "expected" && !e.target.value
                                ? null
                                : e.target.value,
                        )
                      }
                    >
                      {choices[k]?.map((x) => (
                        <MenuItem key={String(x.id)} value={String(x.id)}>
                          {String(x.name)}
                        </MenuItem>
                      ))}
                    </TextField>
                  ))}
              </div>
              {order && (
                <>
                  {lines.map((l, i) => {
                    function update(p: Partial<Line>) {
                      change(
                        "items",
                        lines.map((v, j) => (i === j ? { ...v, ...p } : v)),
                      );
                    }
                    return (
                      <div className="bar" key={i}>
                        <TextField
                          select
                          required
                          label="Product"
                          disabled={!editing}
                          value={l.productId || ""}
                          onChange={(e) => {
                            const p = products.find(
                              (x) => x.id === Number(e.target.value),
                            )!;
                            update({
                              productId: Number(p.id),
                              price: Number(buy ? p.cost : p.price),
                            });
                          }}
                        >
                          {products
                            .filter(
                              (p) => !buy || p.supplierId === row.partnerId,
                            )
                            .map((p) => (
                              <MenuItem key={String(p.id)} value={Number(p.id)}>
                                {String(p.name)}
                              </MenuItem>
                            ))}
                        </TextField>
                        <TextField
                          label="Qty"
                          disabled={!editing}
                          type="number"
                          value={l.quantity}
                          slotProps={{ htmlInput: { min: 1 } }}
                          onChange={(e) =>
                            update({ quantity: Number(e.target.value) })
                          }
                        />
                        <TextField
                          label="Unit price"
                          disabled={!editing}
                          type="number"
                          slotProps={{ htmlInput: { min: 0, step: 0.01 } }}
                          value={l.price}
                          onChange={(e) =>
                            update({ price: Number(e.target.value) })
                          }
                        />
                        {editing && (
                          <Button
                            onClick={() =>
                              change(
                                "items",
                                lines.filter((_, j) => j !== i),
                              )
                            }
                          >
                            Remove
                          </Button>
                        )}
                      </div>
                    );
                  })}
                  {editing && (
                    <Button
                      disabled={!row.partnerId}
                      onClick={() =>
                        change("items", [
                          ...lines,
                          { productId: 0, price: 0, quantity: 1 },
                        ])
                      }
                    >
                      + Add item
                    </Button>
                  )}
                  <b>
                    Total{" "}
                    {money(total(lines, Number(row.tax), Number(row.discount)))}
                  </b>
                </>
              )}
              {editing ? (
                <Button
                  variant="contained"
                  disabled={state.isLoading || (order && !lines.length)}
                  type="submit"
                >
                  Save
                </Button>
              ) : (
                <div className="bar">
                  {["inventory", "products"].includes(path) && (
                    <Button href={"/stock-movements?product=" + row.id}>
                      Movement history
                    </Button>
                  )}
                  {path === "suppliers" && (
                    <Button href={"/products?supplier=" + row.id}>
                      Products
                    </Button>
                  )}
                  {["suppliers", "customers"].includes(path) && (
                    <Button
                      href={
                        "/" +
                        (path === "suppliers" ? "purchase" : "sales") +
                        "-orders?partner=" +
                        row.id
                      }
                    >
                      Order history
                    </Button>
                  )}{" "}
                  {edit && (!order || row.status === "Draft") && (
                    <Button onClick={() => enable(true)}>
                      {stock ? "Adjust stock" : "Edit"}
                    </Button>
                  )}
                  {edit &&
                    order &&
                    steps[String(row.status)]?.map((s) => (
                      <Button
                        key={s}
                        disabled={state.isLoading}
                        variant="contained"
                        onClick={() => submit(s)}
                      >
                        {title(s)}
                      </Button>
                    ))}
                  {edit && !order && !stock && path !== "users" && (
                    <Button color="error" onClick={() => submit("delete")}>
                      Deactivate
                    </Button>
                  )}
                  {order && <Button onClick={() => print()}>Print</Button>}
                </div>
              )}
            </form>
          </DialogContent>
        )}
      </Dialog>
      <Snackbar
        open={!!message}
        autoHideDuration={3000}
        onClose={() => notify("")}
        message={message}
      />
    </>
  );
}

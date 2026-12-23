import {
  Component,
  lazy,
  Suspense,
  useEffect,
  useState,
  type ReactNode,
} from "react";
import { createRoot } from "react-dom/client";
import { Provider, useSelector } from "react-redux";
import {
  BrowserRouter,
  Link,
  useNavigate,
  useLocation,
} from "react-router-dom";
import {
  Button,
  TextField,
  Dialog,
  DialogContent,
  Alert,
  ThemeProvider,
  createTheme,
  CssBaseline,
  IconButton,
  Menu,
  MenuItem,
  LinearProgress,
} from "@mui/material";
import LayersRounded from "@mui/icons-material/LayersRounded";
import MenuRounded from "@mui/icons-material/MenuRounded";
import DarkModeOutlined from "@mui/icons-material/DarkModeOutlined";
import NotificationsNone from "@mui/icons-material/NotificationsNone";
import DashboardOutlined from "@mui/icons-material/DashboardOutlined";
import Inventory2Outlined from "@mui/icons-material/Inventory2Outlined";
import CategoryOutlined from "@mui/icons-material/CategoryOutlined";
import WarehouseOutlined from "@mui/icons-material/WarehouseOutlined";
import SwapHoriz from "@mui/icons-material/SwapHoriz";
import ShoppingCartOutlined from "@mui/icons-material/ShoppingCartOutlined";
import ReceiptLongOutlined from "@mui/icons-material/ReceiptLongOutlined";
import LocalShippingOutlined from "@mui/icons-material/LocalShippingOutlined";
import PeopleOutline from "@mui/icons-material/PeopleOutline";
import BarChart from "@mui/icons-material/BarChart";
import ManageAccountsOutlined from "@mui/icons-material/ManageAccountsOutlined";
import PolicyOutlined from "@mui/icons-material/PolicyOutlined";
import History from "@mui/icons-material/History";
import SettingsOutlined from "@mui/icons-material/SettingsOutlined";
import ArrowForward from "@mui/icons-material/ArrowForward";
import { useForm } from "react-hook-form";
import { store, api, session, title, manager } from "./services/api";
import "@fontsource/inter/400.css";
import "@fontsource/inter/600.css";
import "@fontsource/inter/700.css";
import "./style.css";
const Dashboard = lazy(() => import("./features/dashboard/Dashboard"));
const Records = lazy(() => import("./features/Records"));
const sections = [
  ["dashboard"],
  ["products", "categories", "inventory", "stock-movements"],
  ["purchase-orders", "sales-orders", "suppliers", "customers"],
  ["reports"],
  ["users", "roles", "settings", "audit-logs"],
];
const icons = [
  DashboardOutlined,
  Inventory2Outlined,
  CategoryOutlined,
  WarehouseOutlined,
  SwapHoriz,
  ShoppingCartOutlined,
  ReceiptLongOutlined,
  LocalShippingOutlined,
  PeopleOutline,
  BarChart,
  ManageAccountsOutlined,
  PolicyOutlined,
  SettingsOutlined,
  History,
];
const brand = (
  <strong className="brand">
    <LayersRounded />
    StockFlow
  </strong>
);
function Landing() {
  const [open, set] = useState(false);
  const [login, state] = api.useLoginMutation();
  const nav = useNavigate();
  const { register, handleSubmit } = useForm<{
    email: string;
    password: string;
  }>();
  async function enter(body?: { email: string; password: string }) {
    const res = await login({ url: "auth/" + (body ? "login" : "demo"), body });
    if (res.data) {
      store.dispatch(api.util.resetApiState());
      store.dispatch(session(res.data));
      nav("/dashboard");
    }
  }
  const env = import.meta.env;
  return (
    <div className="landing">
      <header>
        {brand}
        <span style={{ flex: 1 }} />
        {env.VITE_GITHUB && <a href={env.VITE_GITHUB}>GitHub</a>}
        <Button onClick={() => set(true)}>Sign in</Button>
      </header>
      <section>
        <div>
          <small>INVENTORY & ORDER MANAGEMENT</small>
          <h1>
            Manage Inventory.
            <br />
            Simplify Operations.
            <br />
            <em>Grow Your Business.</em>
          </h1>
          <p>
            StockFlow is a full-stack inventory and order management platform
            designed to streamline business operations with real-time inventory
            tracking, purchase management, sales processing, and actionable
            analytics.
          </p>
          <Button
            disabled={state.isLoading}
            variant="contained"
            endIcon={<ArrowForward />}
            onClick={() => enter()}
          >
            Try Live Demo
          </Button>{" "}
          <Button onClick={() => set(true)}>Sign in</Button>
          {state.isError && !open && (
            <Alert severity="error">Demo unavailable</Alert>
          )}
        </div>
        <div className="preview">
          <small>STOCKFLOW &nbsp; / &nbsp; WORKFLOW PREVIEW</small>
          <h2>Stock movement</h2>
          {["Purchase receipt", "Sales issue", "Sales cancellation"].map(
            (s, i) => (
              <article key={s}>
                <SwapHoriz color="primary" />
                <b>{s}</b>
                <span>{i === 1 ? "− Outbound" : "+ Inbound"}</span>
              </article>
            ),
          )}
        </div>
      </section>
      <footer>
        <b>Simplify Inventory. Accelerate Business.</b>
        <p>
          Track stock levels · Approve purchase orders · Process sales · Explore
          reports
        </p>
        React 19 + TypeScript → ASP.NET Core 10 → EF Core → SQL Server
        {env.VITE_VIDEO && (
          <p>
            <a href={env.VITE_VIDEO}>Watch walkthrough</a>
          </p>
        )}
        <p>{env.VITE_DEVELOPER}</p>
      </footer>
      <Dialog open={open} onClose={() => set(false)}>
        <DialogContent>
          <form onSubmit={handleSubmit((v) => enter(v))}>
            <h2>Sign in to StockFlow</h2>
            <TextField
              required
              label="Email"
              type="email"
              {...register("email")}
            />
            <TextField
              required
              label="Password"
              type="password"
              {...register("password")}
            />
            {state.isError && (
              <Alert severity="error">
                {state.error && "status" in state.error && state.error.status === 403
                  ? "Sign-in is restricted. Close this dialog and select Try Live Demo for read-only access."
                  : "Unable to sign in. Check credentials."}
              </Alert>
            )}
            <Button
              disabled={state.isLoading}
              type="submit"
              variant="contained"
            >
              Sign in
            </Button>
          </form>
        </DialogContent>
      </Dialog>
    </div>
  );
}
function App() {
  const user = useSelector(
    (s: ReturnType<typeof store.getState>) => s.auth.user,
  );
  const [login] = api.useLoginMutation();
  const [ready, done] = useState(false);
  const [dark, toggle] = useState(false);
  const [collapsed, collapse] = useState(innerWidth < 850);
  const [anchor, set] = useState<HTMLElement | null>(null);
  const nav = useNavigate(),
    location = useLocation(),
    path = location.pathname.slice(1) || "dashboard";
  useEffect(() => {
    login({ url: "auth/refresh" }).then((r) => {
      if (r.data) store.dispatch(session(r.data));
      done(true);
    });
  }, [login]);
  const visible = (s: string) =>
    s === "settings" ||
    (sections[4].includes(s)
      ? user?.role === "Admin"
      : s !== "reports" || user?.role !== "Staff");
  const theme = createTheme({
    palette: {
      mode: dark ? "dark" : "light",
      primary: { main: dark ? "#93bcff" : "#2563eb" },
      background: { default: dark ? "#0f172a" : "#f8fafc" },
    },
    typography: {
      fontFamily: "Inter,sans-serif",
      button: { textTransform: "none", fontWeight: 600 },
    },
    shape: { borderRadius: 10 },
  });
  const switchTheme = (
    <IconButton aria-label="Toggle theme" onClick={() => toggle(!dark)}>
      <DarkModeOutlined />
    </IconButton>
  );
  return (
    <ThemeProvider theme={theme}>
      <CssBaseline />
      {!ready ? (
        <LinearProgress />
      ) : !user ? (
        <Landing />
      ) : (
        <div className={dark ? "dark" : ""}>
          {!collapsed && (
            <aside>
              {brand}
              {sections.map((group, i) => (
                <div key={i}>
                  {group.some(visible) && (
                    <small>
                      {
                        [
                          "Overview",
                          "Inventory",
                          "Operations",
                          "Analytics",
                          "Administration",
                        ][i]
                      }
                    </small>
                  )}
                  {group.filter(visible).map((s) => {
                    const Icon = icons[sections.flat().indexOf(s)];
                    return (
                      <Link
                        key={s}
                        onClick={() => innerWidth < 850 && collapse(true)}
                        className={path === s ? "current" : ""}
                        to={"/" + s}
                      >
                        <Icon />
                        {title(s)}
                      </Link>
                    );
                  })}
                </div>
              ))}
            </aside>
          )}
          <main className={collapsed ? "" : "offset"}>
            <header>
              <IconButton
                aria-label="Navigation"
                onClick={() => collapse(!collapsed)}
              >
                <MenuRounded />
              </IconButton>
              <span className="crumb">Workspace / {title(path)}</span>
              <input
                placeholder="Search products…"
                aria-label="Search products"
                onKeyDown={(e) =>
                  e.key === "Enter" &&
                  nav(
                    "/products?q=" + encodeURIComponent(e.currentTarget.value),
                  )
                }
              />
              {switchTheme}
              <IconButton
                aria-label="Low stock alerts"
                onClick={() => nav("/inventory?status=Low")}
              >
                <NotificationsNone />
              </IconButton>
              <Button onClick={(e) => set(e.currentTarget)}>
                {user.displayName}
              </Button>
            </header>
            <Menu anchorEl={anchor} open={!!anchor} onClose={() => set(null)}>
              <MenuItem
                onClick={() => {
                  nav("/settings");
                  set(null);
                }}
              >
                {user.email}
              </MenuItem>
              <MenuItem
                onClick={async () => {
                  await login({ url: "auth/logout" });
                  store.dispatch(session(null));
                  store.dispatch(api.util.resetApiState());
                  set(null);
                  nav("/");
                }}
              >
                Sign out
              </MenuItem>
            </Menu>
            {user.role === "Viewer" && (
              <Alert severity="info">Demo workspace · Read-only access</Alert>
            )}
            <div className="content">
              <Suspense fallback={<LinearProgress />}>
                {!sections.flat().includes(path) ? (
                  "Page not found"
                ) : !visible(path) ? (
                  "403 · Access denied"
                ) : path === "settings" ? (
                  <>
                    <h2>{user.displayName}</h2>
                    {user.email} · {user.role} {switchTheme}
                  </>
                ) : path === "roles" ? (
                  <p>
                    Admin · Full access
                    <br />
                    Manager · Inventory, orders and reports
                    <br />
                    Staff · Read catalog and create drafts
                    <br />
                    Viewer · Read-only demo
                  </p>
                ) : ["dashboard", "reports"].includes(path) ? (
                  <Dashboard
                    key={path}
                    reports={path === "reports"}
                    edit={manager(user.role)}
                  />
                ) : (
                  <Records key={location.key} path={path} role={user.role} />
                )}
              </Suspense>
            </div>
          </main>
        </div>
      )}
    </ThemeProvider>
  );
}
class Boundary extends Component<{ children: ReactNode }> {
  state = { failed: false };
  static getDerivedStateFromError() {
    return { failed: true };
  }
  render() {
    return this.state.failed ? (
      <Alert severity="error">
        Unable to render workspace. Reload to retry.
      </Alert>
    ) : (
      this.props.children
    );
  }
}
createRoot(document.getElementById("root")!).render(
  <Boundary>
    <Provider store={store}>
      <BrowserRouter>
        <App />
      </BrowserRouter>
    </Provider>
  </Boundary>,
);

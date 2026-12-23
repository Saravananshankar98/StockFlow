import {
  createApi,
  fetchBaseQuery,
  type FetchArgs,
} from "@reduxjs/toolkit/query/react";
import {
  configureStore,
  createSlice,
  type PayloadAction,
} from "@reduxjs/toolkit";
export type Session = {
  token: string;
  email: string;
  role: string;
  displayName: string;
};
export type Line = { productId: number; quantity: number; price: number };
export type Row = Record<string, string | number | boolean | Line[] | null>;
export type Page = { items: Row[]; total: number };
const auth = createSlice({
  name: "auth",
  initialState: { user: null as Session | null },
  reducers: {
    session(s, a: PayloadAction<Session | null>) {
      s.user = a.payload;
    },
  },
});
export const { session } = auth.actions;
const raw = fetchBaseQuery({
  baseUrl: import.meta.env.VITE_API || "/api/v1/",
  credentials: "include",
  prepareHeaders(h, { getState }) {
    h.set("X-StockFlow", "1");
    const user = (getState() as { auth: { user: Session | null } }).auth.user;
    if (user) h.set("Authorization", "Bearer " + user.token);
    return h;
  },
});
let pending: Promise<void> | undefined;
export const api = createApi({
  baseQuery: async (args: string | FetchArgs, ctx, opt) => {
    let result = await raw(args, ctx, opt);
    if (
      result.error?.status === 401 &&
      !(typeof args === "string" ? args : args.url).startsWith("auth/")
    ) {
      pending ??= Promise.resolve(
        raw({ url: "auth/refresh", method: "POST" }, ctx, opt),
      )
        .then((r) => {
          ctx.dispatch(session((r.data as Session) || null));
        })
        .finally(() => (pending = undefined));
      await pending;
      result = await raw(args, ctx, opt);
    }
    return result;
  },
  tagTypes: ["Data"],
  endpoints: (b) => ({
    list: b.query<Page, string>({
      query: (url) => url,
      providesTags: ["Data"],
    }),
    summary: b.query<Summary, string>({
      query: (q) => "dashboard/summary" + q,
      providesTags: ["Data"],
    }),
    login: b.mutation<Session, FetchArgs>({
      query: (x) => ({ ...x, method: "POST" }),
    }),
    save: b.mutation<unknown, FetchArgs>({
      query: (x) => ({ method: "POST", ...x }),
      invalidatesTags: ["Data"],
    }),
  }),
});
export type Summary = {
  metrics: Record<string, number>;
  trend: Row[];
  breakdown: Row[];
  top: Row[];
  statuses: Row[];
  alerts: Row[];
  recent: Row[];
  movements: Row[];
  suppliers: Row[];
};
export const store = configureStore({
  reducer: { auth: auth.reducer, [api.reducerPath]: api.reducer },
  middleware: (g) => g().concat(api.middleware),
});
export function errorText(error: unknown) {
  const data = (
    error as { data?: { title?: string; errors?: Record<string, string[]> } }
  )?.data;
  return data?.errors
    ? Object.values(data.errors).flat().join(" ")
    : data?.title || "Request failed. Check your connection and permissions.";
}
export const money = (v: number) =>
  v.toLocaleString("en-IN", {
    style: "currency",
    currency: "INR",
    maximumFractionDigits: 2,
  });
export const title = (v: string) =>
  v
    .replace(/-/g, " ")
    .replace(/([A-Z])/g, " $1")
    .replace(/\b\w/g, (s) => s.toUpperCase());
export const manager = (role: string) => ["Admin", "Manager"].includes(role);

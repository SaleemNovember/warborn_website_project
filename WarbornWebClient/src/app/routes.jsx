import { Route, Routes } from "react-router-dom"
import AppLayout from "../components/layout/AppLayout"
import ProtectedRoute from "./ProtectedRoute"
import Home from "../pages/Home"
import Register from "../pages/Register"
import Member from "../pages/Member"
import Clan from "../pages/Clan"
import CreateClan from "../pages/CreateClan"
import ClanManage from "../pages/ClanManage"
import Event from "../pages/Event"
import Leaderboard from "../pages/Leaderboard"
import JoinUs from "../pages/JoinUs"
import NotFound from "../pages/NotFound"

const AppRoutes = () => {
    return (
        <Routes>
            <Route element={<AppLayout />}>
                <Route path="/" element={<Home />} />
                <Route path="/register" element={<Register />} />
                <Route path="/member" element={<Member />} />
                <Route path="/clan" element={<Clan />} />
                <Route
                    path="/clan/create"
                    element={<ProtectedRoute><CreateClan /></ProtectedRoute>}
                />
                <Route
                    path="/clan/manage"
                    element={<ProtectedRoute><ClanManage /></ProtectedRoute>}
                />
                <Route path="/event" element={<Event />} />
                <Route path="/leaderboard" element={<Leaderboard />} />
                <Route path="/joinus" element={<JoinUs />} />
                <Route path="*" element={<NotFound />} />
            </Route>
        </Routes>
    )
}

export default AppRoutes

import { Outlet } from "react-router-dom"
import Navbar from "./Navbar"
import Footer from "./Footer"

const AppLayout = () => {
    return (
        <>
            <Navbar />
            <div className="app-content">
                <Outlet />
            </div>
            <Footer />
        </>
    )
}

export default AppLayout

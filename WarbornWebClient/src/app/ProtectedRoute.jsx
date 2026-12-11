import { Navigate, useLocation } from "react-router-dom"
import { useAuth } from "../context/AuthContext"

const ProtectedRoute = ({ children }) => {
    const { isLoggedIn } = useAuth()
    const location = useLocation()

    if (!isLoggedIn) {
        const from = `${location.pathname}${location.search}`

        return (
            <Navigate
                to={{ pathname: "/", hash: "#login-section" }}
                replace
                state={from !== "/" ? { from } : undefined}
            />
        )
    }

    return children
}

export default ProtectedRoute
